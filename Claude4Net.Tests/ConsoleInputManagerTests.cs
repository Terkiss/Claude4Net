using System;
using System.Collections.Generic;
using Claude4Net.Cli.Ui;
using Claude4Net.Cli.Ui.Events;
using Claude4Net.Cli.Ui.Input;
using Claude4Net.Cli.Ui.Rendering.HistoryCells;
using Xunit;

namespace Claude4Net.Tests;

public class ConsoleInputManagerTests
{
    [Fact]
    public void ConsoleInputEvent_MouseWheelUp_PropertiesAreCorrect()
    {
        var evt = new ConsoleInputEvent
        {
            Kind = ConsoleEventKind.MouseWheelUp,
            WheelDeltaLines = 3
        };

        Assert.Equal(ConsoleEventKind.MouseWheelUp, evt.Kind);
        Assert.Equal(3, evt.WheelDeltaLines);
    }

    [Fact]
    public void ConsoleInputEvent_MouseWheelDown_PropertiesAreCorrect()
    {
        var evt = new ConsoleInputEvent
        {
            Kind = ConsoleEventKind.MouseWheelDown,
            WheelDeltaLines = 3
        };

        Assert.Equal(ConsoleEventKind.MouseWheelDown, evt.Kind);
        Assert.Equal(3, evt.WheelDeltaLines);
    }

    [Fact]
    public void ScrollEvents_WheelUpAndDown_UpdatesScrollStateAccurately()
    {
        var state = new LumenState();
        Assert.True(state.Scroll.AutoScroll);
        Assert.Equal(0, state.Scroll.ScrollOffset);

        // 1. Wheel up by 3 lines
        state = LumenReducer.Reduce(state, new ScrollUpRequestedEvent(3));
        Assert.False(state.Scroll.AutoScroll);
        Assert.Equal(3, state.Scroll.ScrollOffset);

        // 2. Wheel up again by 3 lines (cumulative 6 lines)
        state = LumenReducer.Reduce(state, new ScrollUpRequestedEvent(3));
        Assert.False(state.Scroll.AutoScroll);
        Assert.Equal(6, state.Scroll.ScrollOffset);

        // 3. Wheel down by 3 lines
        state = LumenReducer.Reduce(state, new ScrollDownRequestedEvent(3));
        Assert.False(state.Scroll.AutoScroll);
        Assert.Equal(3, state.Scroll.ScrollOffset);

        // 4. Wheel down to bottom (0 lines) -> auto-scroll is pinned back to true
        state = LumenReducer.Reduce(state, new ScrollDownRequestedEvent(3));
        Assert.True(state.Scroll.AutoScroll);
        Assert.Equal(0, state.Scroll.ScrollOffset);

        // 5. Overshoot wheel down does not make offset negative
        state = LumenReducer.Reduce(state, new ScrollDownRequestedEvent(5));
        Assert.True(state.Scroll.AutoScroll);
        Assert.Equal(0, state.Scroll.ScrollOffset);
    }

    [Fact]
    public void ThinkingCell_GetRenderable_RendersSpinnerWhenActive()
    {
        var cell = new ThinkingCell("Thinking deep thoughts...");
        cell.IsActive = true;
        cell.IsExpanded = false;

        var renderable = cell.GetRenderable();
        Assert.NotNull(renderable);

        cell.IsActive = false;
        var collapsedRenderable = cell.GetRenderable();
        Assert.NotNull(collapsedRenderable);
    }

    [Fact]
    public void ThinkingCell_DefaultExpanded_And_FormatsWithBoldAsterisks()
    {
        var cell = new ThinkingCell("분석 및 설계 진행 중");
        Assert.True(cell.IsExpanded);
        Assert.Equal("**분석 및 설계 진행 중**", cell.ToPlainText());

        // Active state rendering
        cell.IsActive = true;
        var activeRenderable = cell.GetRenderable();
        Assert.NotNull(activeRenderable);

        // Inactive/Completed state rendering
        cell.IsActive = false;
        var completedRenderable = cell.GetRenderable();
        Assert.NotNull(completedRenderable);

        // Empty content inactive rendering (must not throw 'Could not find color or style 사고')
        var emptyCell = new ThinkingCell("");
        emptyCell.IsActive = false;
        var emptyRenderable = emptyCell.GetRenderable();
        Assert.NotNull(emptyRenderable);
    }
}
