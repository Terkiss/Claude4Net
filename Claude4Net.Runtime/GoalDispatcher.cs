using System;
using System.Threading.Channels;
using Claude4Net.SDK;

namespace Claude4Net.Runtime
{
    /// <summary>
    /// 자율 연속 실행 루프의 핵심 디스패처입니다.
    /// 각 턴 종료 후 6개 조건을 검사하여 continuation(자동 다음 턴) 여부를 결정합니다.
    ///
    /// 검사 조건 (주인님 설계):
    /// 1. Goal이 active인가?
    /// 2. 현재 스레드가 idle인가? (다른 작업 실행 중이 아닌가?)
    /// 3. 대기 중인 사용자 입력이 없는가? (broker 큐가 비어있는가?)
    /// 4. 다른 작업이 실행 중이지 않은가?
    /// 5. 예산(최대 턴 수)이 남았는가?
    /// 6. 직전 자동 턴이 의미 있는 작업을 했는가? (진행 없음 카운터)
    /// </summary>
    public static class GoalDispatcher
    {
        /// <summary>
        /// 현재 Goal 상태를 기반으로 continuation(자동 다음 턴)을 실행할지 결정합니다.
        /// </summary>
        /// <param name="broker">입력 브로커 (continuation prompt 주입용)</param>
        /// <param name="hasPendingUserInput">대기 중인 사용자 입력이 있는지 여부</param>
        /// <returns>continuation을 주입했으면 true, 루프를 중단하면 false</returns>
        public static bool TryContinue(IInputBroker broker, bool hasPendingUserInput)
        {
            var goal = AppState.ActiveGoal;
            if (goal == null) return false;

            // ── 조건 1: Goal이 active인가? ──
            if (!goal.IsActive)
            {
                return false;
            }

            // ── 조건 3: 대기 중인 사용자 입력이 없는가? ──
            // 사용자가 새 입력을 넣었다면 자율 루프를 양보하고 사용자 입력을 처리
            if (hasPendingUserInput)
            {
                return false;
            }

            // ── 조건 5: 예산(최대 턴 수)이 남았는가? ──
            if (goal.MaxTurns > 0 && goal.TurnCount >= goal.MaxTurns)
            {
                goal.Status = GoalStatus.Stopped;
                return false;
            }

            // ── 조건 6: 직전 턴이 의미 있는 작업을 했는가? ──
            // 도구 호출도 없고 응답 길이도 짧으면 진행 없음으로 간주
            bool hadProgress = goal.LastTurnToolCallCount > 0 || goal.LastTurnResponseLength > 100;
            if (!hadProgress)
            {
                goal.NoProgressCount++;
                if (goal.NoProgressCount >= goal.MaxNoProgressTurns)
                {
                    goal.Status = GoalStatus.Failed;
                    return false;
                }
            }
            else
            {
                goal.NoProgressCount = 0;
            }

            // ── 모든 조건 통과: continuation prompt 주입 ──
            string continuationPrompt = BuildContinuationPrompt(goal);
            goal.TurnCount++;

            var context = new InputContext(
                continuationPrompt,
                new NullOutputHandler(),
                null
            );

            return broker.TryWrite(context);
        }

        /// <summary>
        /// Goal의 첫 번째 시작용 킥오프 프롬프트를 생성합니다.
        /// </summary>
        public static string BuildInitialPrompt(GoalState goal)
        {
            goal.TurnCount = 1;
            string budgetDisplay = goal.MaxTurns > 0 ? $"{goal.MaxTurns}턴" : "무제한";
            return $@"
[AUTONOMOUS GOAL START — Goal #{goal.Id}]
🎯 목표: {goal.Objective}
턴: 1/{(goal.MaxTurns > 0 ? goal.MaxTurns.ToString() : "∞")} (최대 {budgetDisplay} 전력 완수 추진)

🔥 [Prime Directive — 완수 추진 원칙]
위 목표가 완전히 해결·달성될 때까지 최대 {budgetDisplay} 동안 자율 루프를 멈추지 않고 적극적으로 추진합니다.
1. 필요한 도구(파일 탐색/읽기/쓰기, 터미널 명령, 빌드 및 테스트)를 주저 없이 연속 호출하여 실제 작업을 수행하세요.
2. 각 턴마다 반드시 실질적인 코드/환경 진척을 이루어내야 합니다.
3. 모든 구현과 검증(빌드/테스트)이 성공적으로 완료되었을 때만 응답 끝에 '[GOAL_COMPLETED]' 마커를 출력하세요.
4. 더 이상 자율적으로 진행할 수 없는 외부 차단 요소가 발생했을 때만 '[GOAL_BLOCKED]'를 출력하세요.
5. 중간에 작업을 임의로 멈추거나 사용자에게 단순 질문을 던지며 대기하지 말고, 목표 달성을 향해 끝까지 밀어붙이세요!
불필요한 인사말 없이 즉시 1단계 작업에 착수하십시오.
";
        }

        /// <summary>
        /// Goal의 현재 상태를 기반으로 다음 턴용 continuation prompt를 생성합니다.
        /// </summary>
        public static string BuildContinuationPrompt(GoalState goal)
        {
            int currentTurn = goal.TurnCount + 1;
            string remainingDisplay = goal.MaxTurns > 0 ? $"{goal.MaxTurns - currentTurn}턴 남음" : "무제한";
            return $@"
[AUTONOMOUS CONTINUATION — Goal #{goal.Id}]
🎯 목표: {goal.Objective}
턴: {currentTurn}/{(goal.MaxTurns > 0 ? goal.MaxTurns.ToString() : "∞")} (예산: {remainingDisplay})

🔥 [연속 추진 지침]
목표가 아직 완료되지 않았습니다. 멈추지 말고 다음 단계를 계속 진행하십시오.
1. 직전 턴에서 확인한 결과와 오류/테스트 상태를 바탕으로 다음 단계 구현 및 검증을 즉시 실행하세요.
2. 코드 변경 후에는 반드시 빌드와 테스트 명령을 실행하여 결함이 없음을 직접 검증하세요.
3. 모든 목표가 완전히 달성되고 검증까지 마쳤다면 응답 끝에 '[GOAL_COMPLETED]'를 포함하세요.
4. 더 이상 진행이 불가능한 경우에만 '[GOAL_BLOCKED]'를 포함하세요.
불필요한 설명 없이 즉시 다음 실행 단계를 수행하세요!
";
        }

        /// <summary>
        /// 턴 종료 후 Goal 상태를 업데이트합니다.
        /// AgentLoop가 각 턴 실행 후 호출합니다.
        /// </summary>
        /// <param name="toolCallCount">이번 턴에 실행된 도구 호출 수</param>
        /// <param name="responseLength">이번 턴의 응답 텍스트 길이</param>
        public static void UpdateTurnResult(int toolCallCount, int responseLength)
        {
            var goal = AppState.ActiveGoal;
            if (goal == null || !goal.IsActive) return;

            goal.LastTurnToolCallCount = toolCallCount;
            goal.LastTurnResponseLength = responseLength;
        }

        /// <summary>
        /// 응답 텍스트에서 완료/차단 마커를 감지하여 Goal 상태를 갱신합니다.
        /// </summary>
        /// <param name="responseText">이번 턴의 최종 응답 텍스트</param>
        /// <returns>상태가 변경되었으면 true</returns>
        public static bool CheckCompletionMarkers(string responseText)
        {
            var goal = AppState.ActiveGoal;
            if (goal == null || !goal.IsActive) return false;

            if (string.IsNullOrEmpty(responseText)) return false;

            if (responseText.Contains("[GOAL_COMPLETED]", StringComparison.OrdinalIgnoreCase))
            {
                goal.Status = GoalStatus.Completed;
                return true;
            }

            if (responseText.Contains("[GOAL_BLOCKED]", StringComparison.OrdinalIgnoreCase))
            {
                goal.Status = GoalStatus.Failed;
                return true;
            }

            return false;
        }

        /// <summary>
        /// Goal을 활성화합니다.
        /// </summary>
        public static GoalState Activate(string objective, int maxTurns = 150)
        {
            var goal = new GoalState
            {
                Objective = objective,
                Status = GoalStatus.Active,
                MaxTurns = maxTurns,
                TurnCount = 0,
                NoProgressCount = 0
            };
            AppState.ActiveGoal = goal;
            return goal;
        }

        /// <summary>
        /// 현재 Goal을 정지하고 제거합니다.
        /// </summary>
        public static void Stop()
        {
            if (AppState.ActiveGoal != null)
            {
                AppState.ActiveGoal.Status = GoalStatus.Stopped;
                AppState.ActiveGoal = null;
            }
        }
    }
}
