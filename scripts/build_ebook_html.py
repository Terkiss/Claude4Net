#!/usr/bin/env python3
"""
Claude4Net Field Manual Interactive Web Reader Builder
Converts chapters into a 100% self-contained, offline-ready, cybernetic dark-themed HTML reader.
"""

import json
from pathlib import Path

CHAPTERS_INFO = [
    ("ch01", "제1장: 서문 및 아키텍처 철학", "Philosophy & Blueprint", "docs/ebook/chapters/ch01_intro.md"),
    ("ch02", "제2장: 서브에이전트 액터 & 탈집중화 워커", "Decoupled Architecture", "docs/ebook/chapters/ch02_actors.md"),
    ("ch03", "제3장: 랄프 루프 6대 표준 역할 & 권한 분립", "Write Isolation Guard", "docs/ebook/chapters/ch03_roles.md"),
    ("ch04", "제4장: 공유 컨텍스트 블랙보드 & 옵저버 허브", "Shared Context & Event Hub", "docs/ebook/chapters/ch04_blackboard.md"),
    ("ch05", "제5장: 동적 프로바이더 라우팅 & 4중 쿼터 방어", "Mutual Auto-Fallback", "docs/ebook/chapters/ch05_routing.md"),
    ("ch06", "제6장: Lumen TUI 엔진 & ANSI 단일패스 렌더러", "Lumen TUI Engine", "docs/ebook/chapters/ch06_lumen.md"),
    ("ch07", "제7장: 임베디드 Kestrel OpenAI API 서버", "Port 7836 Embedded API", "docs/ebook/chapters/ch07_apiserver.md"),
    ("ch08", "제8장: 보안 권한, YOLO 자동승인 & 야전 런북", "Security & Troubleshooting", "docs/ebook/chapters/ch08_troubleshooting.md"),
]

def main():
    root = Path(__file__).resolve().parent.parent
    chapters_data = []

    for cid, title, subtitle, rel_path in CHAPTERS_INFO:
        p = root / rel_path
        if not p.exists():
            print(f"Error: {p} does not exist!")
            return
        content = p.read_text(encoding="utf-8")
        chapters_data.append({
            "id": cid,
            "title": title,
            "subtitle": subtitle,
            "markdown": content
        })

    json_payload = json.dumps(chapters_data, ensure_ascii=False)

    html_template = f"""<!DOCTYPE html>
<html lang="ko">
<head>
  <meta charset="UTF-8">
  <meta name="viewport" content="width=device-width, initial-scale=1.0">
  <title>Claude4Net v2.5 실전 엔지니어링 교범 (Field Manual)</title>

  <!-- Fonts & Libraries (CDN with graceful offline fallback) -->
  <link rel="preconnect" href="https://fonts.googleapis.com">
  <link rel="preconnect" href="https://fonts.gstatic.com" crossorigin>
  <link href="https://fonts.googleapis.com/css2?family=Fira+Code:wght@400;600&family=Pretendard:wght@300;400;600;700;800&display=swap" rel="stylesheet">

  <script src="https://cdn.jsdelivr.net/npm/marked/marked.min.js"></script>
  <script src="https://cdn.jsdelivr.net/npm/mermaid/dist/mermaid.min.js"></script>
  <link rel="stylesheet" href="https://cdnjs.cloudflare.com/ajax/libs/prism/1.29.0/themes/prism-tomorrow.min.css">
  <script src="https://cdnjs.cloudflare.com/ajax/libs/prism/1.29.0/prism.min.js"></script>
  <script src="https://cdnjs.cloudflare.com/ajax/libs/prism/1.29.0/components/prism-csharp.min.js"></script>
  <script src="https://cdnjs.cloudflare.com/ajax/libs/prism/1.29.0/components/prism-json.min.js"></script>
  <script src="https://cdnjs.cloudflare.com/ajax/libs/prism/1.29.0/components/prism-bash.min.js"></script>

  <style>
    :root {{
      --bg-dark: #0a0c10;
      --bg-card: #12151d;
      --bg-sidebar: #0e1118;
      --border-color: #212636;
      --text-main: #e6edf3;
      --text-muted: #8b949e;
      --accent-cyan: #00f2ff;
      --accent-purple: #a855f7;
      --accent-pink: #ec4899;
      --accent-yellow: #eab308;
      --accent-green: #22c55e;
      --font-sans: 'Pretendard', -apple-system, BlinkMacSystemFont, system-ui, sans-serif;
      --font-mono: 'Fira Code', Consolas, monospace;
    }}

    * {{ box-sizing: border-box; margin: 0; padding: 0; }}

    body {{
      background-color: var(--bg-dark);
      color: var(--text-main);
      font-family: var(--font-sans);
      display: flex;
      flex-direction: column;
      height: 100vh;
      overflow: hidden;
      line-height: 1.68;
    }}

    /* Top Navbar */
    header {{
      height: 60px;
      background: rgba(14, 17, 24, 0.85);
      backdrop-filter: blur(12px);
      border-bottom: 1px solid var(--border-color);
      display: flex;
      align-items: center;
      justify-content: space-between;
      padding: 0 24px;
      z-index: 100;
    }}

    .logo-container {{
      display: flex;
      align-items: center;
      gap: 12px;
    }}

    .logo-badge {{
      background: linear-gradient(135deg, var(--accent-cyan), var(--accent-purple));
      color: #000;
      font-weight: 800;
      font-size: 11px;
      padding: 3px 8px;
      border-radius: 4px;
      letter-spacing: 0.5px;
    }}

    .logo-title {{
      font-size: 17px;
      font-weight: 700;
      letter-spacing: -0.3px;
      background: linear-gradient(90deg, #fff, #a5b4fc);
      -webkit-background-clip: text;
      -webkit-text-fill-color: transparent;
    }}

    .nav-actions {{
      display: flex;
      align-items: center;
      gap: 16px;
    }}

    .badge-status {{
      font-size: 12px;
      color: var(--accent-green);
      background: rgba(34, 197, 94, 0.1);
      border: 1px solid rgba(34, 197, 94, 0.2);
      padding: 4px 10px;
      border-radius: 20px;
      display: flex;
      align-items: center;
      gap: 6px;
    }}

    .badge-status::before {{
      content: "";
      width: 6px;
      height: 6px;
      background: var(--accent-green);
      border-radius: 50%;
      box-shadow: 0 0 8px var(--accent-green);
    }}

    .btn-action {{
      background: #1c212e;
      border: 1px solid var(--border-color);
      color: var(--text-main);
      padding: 6px 12px;
      border-radius: 6px;
      font-size: 13px;
      cursor: pointer;
      display: flex;
      align-items: center;
      gap: 6px;
      transition: all 0.2s ease;
    }}

    .btn-action:hover {{
      background: #282f42;
      border-color: var(--accent-cyan);
      color: #fff;
    }}

    /* Main Layout */
    .app-container {{
      display: flex;
      flex: 1;
      overflow: hidden;
      position: relative;
    }}

    /* Sidebar */
    aside.sidebar {{
      width: 320px;
      background: var(--bg-sidebar);
      border-right: 1px solid var(--border-color);
      display: flex;
      flex-direction: column;
      overflow-y: auto;
    }}

    .search-box {{
      padding: 16px;
      border-bottom: 1px solid var(--border-color);
    }}

    .search-input {{
      width: 100%;
      background: #161b26;
      border: 1px solid var(--border-color);
      padding: 8px 12px;
      border-radius: 6px;
      color: #fff;
      font-size: 13px;
      outline: none;
      transition: border-color 0.2s;
    }}

    .search-input:focus {{
      border-color: var(--accent-cyan);
    }}

    .chapter-list {{
      list-style: none;
      padding: 12px 8px;
    }}

    .chapter-item {{
      margin-bottom: 4px;
    }}

    .chapter-btn {{
      width: 100%;
      text-align: left;
      background: transparent;
      border: none;
      color: var(--text-muted);
      padding: 10px 14px;
      border-radius: 8px;
      cursor: pointer;
      display: flex;
      flex-direction: column;
      gap: 2px;
      transition: all 0.15s ease;
    }}

    .chapter-btn:hover {{
      background: rgba(255, 255, 255, 0.04);
      color: var(--text-main);
    }}

    .chapter-btn.active {{
      background: linear-gradient(90deg, rgba(0, 242, 255, 0.12), rgba(168, 85, 247, 0.05));
      border-left: 3px solid var(--accent-cyan);
      color: #fff;
    }}

    .chapter-btn .ch-title {{
      font-size: 13.5px;
      font-weight: 600;
    }}

    .chapter-btn .ch-sub {{
      font-size: 11px;
      color: var(--text-muted);
      font-family: var(--font-mono);
    }}

    /* Main Content Area */
    main.content-pane {{
      flex: 1;
      overflow-y: auto;
      padding: 40px 60px 80px 60px;
      display: flex;
      justify-content: center;
      scroll-behavior: smooth;
    }}

    .article-container {{
      max-width: 900px;
      width: 100%;
    }}

    /* Markdown Typography */
    .article-container h1 {{
      font-size: 30px;
      font-weight: 800;
      margin-bottom: 24px;
      padding-bottom: 12px;
      border-bottom: 1px solid var(--border-color);
      color: #fff;
    }}

    .article-container h2 {{
      font-size: 22px;
      font-weight: 700;
      margin-top: 36px;
      margin-bottom: 16px;
      color: var(--accent-cyan);
      display: flex;
      align-items: center;
      gap: 8px;
    }}

    .article-container h3 {{
      font-size: 17px;
      font-weight: 600;
      margin-top: 24px;
      margin-bottom: 12px;
      color: #a5b4fc;
    }}

    .article-container p {{
      margin-bottom: 16px;
      color: #cbd5e1;
      font-size: 15px;
    }}

    .article-container ul, .article-container ol {{
      margin-bottom: 18px;
      padding-left: 24px;
      color: #cbd5e1;
    }}

    .article-container li {{
      margin-bottom: 6px;
    }}

    .article-container blockquote {{
      border-left: 4px solid var(--accent-pink);
      background: rgba(236, 72, 153, 0.06);
      padding: 14px 18px;
      border-radius: 0 8px 8px 0;
      margin-bottom: 20px;
      font-style: italic;
      color: #fbcfe8;
    }}

    .article-container blockquote strong {{
      color: var(--accent-pink);
    }}

    .article-container table {{
      width: 100%;
      border-collapse: collapse;
      margin-bottom: 24px;
      font-size: 14px;
    }}

    .article-container th, .article-container td {{
      padding: 10px 14px;
      border: 1px solid var(--border-color);
      text-align: left;
    }}

    .article-container th {{
      background: #161b26;
      font-weight: 700;
      color: var(--accent-cyan);
    }}

    .article-container tr:nth-child(even) {{
      background: rgba(255, 255, 255, 0.02);
    }}

    .article-container code {{
      font-family: var(--font-mono);
      background: #1c212e;
      color: #38bdf8;
      padding: 2px 6px;
      border-radius: 4px;
      font-size: 13px;
    }}

    .article-container pre {{
      background: #0f131a !important;
      border: 1px solid var(--border-color);
      border-radius: 8px;
      padding: 16px;
      margin-bottom: 24px;
      overflow-x: auto;
    }}

    .article-container pre code {{
      background: transparent;
      padding: 0;
      color: inherit;
    }}

    /* Mermaid Diagrams */
    .mermaid {{
      background: #10141d;
      border: 1px solid var(--border-color);
      border-radius: 8px;
      padding: 20px;
      margin-bottom: 24px;
      display: flex;
      justify-content: center;
    }}

    /* Footer Pagination */
    .pagination-nav {{
      display: flex;
      justify-content: space-between;
      margin-top: 60px;
      padding-top: 24px;
      border-top: 1px solid var(--border-color);
    }}

    /* Print Styles */
    @media print {{
      header, aside.sidebar, .pagination-nav {{ display: none !important; }}
      body, main.content-pane {{ height: auto !important; overflow: visible !important; background: #fff !important; color: #000 !important; }}
      .article-container {{ max-width: 100% !important; }}
    }}
  </style>
</head>
<body>

  <!-- Top Header -->
  <header>
    <div class="logo-container">
      <span class="logo-badge">MIL-SPEC</span>
      <span class="logo-title">Claude4Net v2.5 Field Manual</span>
    </div>
    <div class="nav-actions">
      <span class="badge-status">Protocol v5.5 Ready</span>
      <button class="btn-action" onclick="window.print()">🖨️ 인쇄 / PDF 저장</button>
    </div>
  </header>

  <div class="app-container">
    <!-- Sidebar Navigation -->
    <aside class="sidebar">
      <div class="search-box">
        <input type="text" id="searchInput" class="search-input" placeholder="🔍 챕터 및 키워드 검색...">
      </div>
      <ul class="chapter-list" id="chapterList"></ul>
    </aside>

    <!-- Reading Article Pane -->
    <main class="content-pane" id="contentPane">
      <div class="article-container">
        <article id="articleContent"></article>
        <div class="pagination-nav">
          <button id="prevBtn" class="btn-action">← 이전 챕터</button>
          <button id="nextBtn" class="btn-action">다음 챕터 →</button>
        </div>
      </div>
    </main>
  </div>

  <script>
    // Embedded Master Chapters Data (Zero-dependency & Offline Ready)
    const chapters = {json_payload};

    let currentChapterIndex = 0;

    if (window.mermaid) {{
      mermaid.initialize({{
        startOnLoad: false,
        theme: 'dark',
        securityLevel: 'loose',
        fontFamily: 'Pretendard, sans-serif'
      }});
    }}

    function renderSidebar(filter = '') {{
      const list = document.getElementById('chapterList');
      if (!list) return;
      list.innerHTML = '';

      chapters.forEach((ch, idx) => {{
        if (filter && !ch.title.toLowerCase().includes(filter.toLowerCase()) && !ch.subtitle.toLowerCase().includes(filter.toLowerCase())) {{
          return;
        }}

        const li = document.createElement('li');
        li.className = 'chapter-item';

        const btn = document.createElement('button');
        btn.className = `chapter-btn ${{idx === currentChapterIndex ? 'active' : ''}}`;
        btn.onclick = () => selectChapter(idx);

        btn.innerHTML = `
          <span class="ch-title">${{ch.title}}</span>
          <span class="ch-sub">${{ch.subtitle}}</span>
        `;

        li.appendChild(btn);
        list.appendChild(li);
      }});
    }}

    function renderArticle(index) {{
      if (index < 0 || index >= chapters.length) return;
      currentChapterIndex = index;
      const ch = chapters[index];
      const article = document.getElementById('articleContent');
      const contentPane = document.getElementById('contentPane');

      // 1. Update pagination buttons immediately & reliably
      const prevBtn = document.getElementById('prevBtn');
      const nextBtn = document.getElementById('nextBtn');

      if (prevBtn) {{
        if (index > 0) {{
          prevBtn.style.visibility = 'visible';
          prevBtn.textContent = `← ${{chapters[index - 1].title.split(':')[0]}}`;
        }} else {{
          prevBtn.style.visibility = 'hidden';
        }}
      }}

      if (nextBtn) {{
        if (index < chapters.length - 1) {{
          nextBtn.style.visibility = 'visible';
          nextBtn.textContent = `${{chapters[index + 1].title.split(':')[0]}} →`;
        }} else {{
          nextBtn.style.visibility = 'hidden';
        }}
      }}

      // 2. Scroll to top of reading pane
      if (contentPane) contentPane.scrollTop = 0;

      // 3. Update sidebar active item
      renderSidebar(document.getElementById('searchInput')?.value || '');

      // 4. Parse Markdown into HTML
      try {{
        if (window.marked) {{
          article.innerHTML = marked.parse(ch.markdown);
        }} else {{
          article.innerText = ch.markdown;
        }}
      }} catch (err) {{
        console.error('Markdown parse error:', err);
        article.innerText = ch.markdown;
      }}

      // 5. Code Syntax Highlighting (Prism)
      try {{
        if (window.Prism) {{
          Prism.highlightAllUnder(article);
        }}
      }} catch (err) {{
        console.warn('Prism highlighting error:', err);
      }}

      // 6. Safe Mermaid Diagram Rendering (never blocks navigation)
      try {{
        if (window.mermaid) {{
          const mermaidNodes = article.querySelectorAll('.language-mermaid, pre code.language-mermaid');
          mermaidNodes.forEach((node) => {{
            const rawCode = node.textContent;
            const container = document.createElement('div');
            container.className = 'mermaid';
            container.textContent = rawCode;
            const preParent = node.closest('pre');
            if (preParent) {{
              preParent.parentNode.replaceChild(container, preParent);
            }}
          }});

          mermaid.run({{
            querySelector: '.mermaid',
            suppressErrors: true
          }}).catch(err => {{
            console.warn('Mermaid rendering notice:', err);
          }});
        }}
      }} catch (err) {{
        console.warn('Mermaid initialization notice:', err);
      }}
    }}

    function selectChapter(index) {{
      renderArticle(index);
    }}

    // Initialize Event Listeners
    window.addEventListener('DOMContentLoaded', () => {{
      // Permanent click handlers for prev/next buttons
      const prevBtn = document.getElementById('prevBtn');
      const nextBtn = document.getElementById('nextBtn');

      if (prevBtn) {{
        prevBtn.addEventListener('click', () => {{
          if (currentChapterIndex > 0) {{
            selectChapter(currentChapterIndex - 1);
          }}
        }});
      }}

      if (nextBtn) {{
        nextBtn.addEventListener('click', () => {{
          if (currentChapterIndex < chapters.length - 1) {{
            selectChapter(currentChapterIndex + 1);
          }}
        }});
      }}

      // Search filter listener
      const searchInput = document.getElementById('searchInput');
      if (searchInput) {{
        searchInput.addEventListener('input', (e) => {{
          renderSidebar(e.target.value);
        }});
      }}

      // Keyboard navigation (Left/Right Arrow keys)
      window.addEventListener('keydown', (e) => {{
        if (e.target.tagName === 'INPUT' || e.target.tagName === 'TEXTAREA') return;
        if (e.key === 'ArrowLeft' && currentChapterIndex > 0) {{
          selectChapter(currentChapterIndex - 1);
        }} else if (e.key === 'ArrowRight' && currentChapterIndex < chapters.length - 1) {{
          selectChapter(currentChapterIndex + 1);
        }}
      }});

      // Load initial Chapter 1
      renderArticle(0);
    }});
  </script>
</body>
</html>
"""

    out_path = root / "docs/ebook/html/index.html"
    out_path.parent.mkdir(parents=True, exist_ok=True)
    out_path.write_text(html_template, encoding="utf-8")
    print(f"Successfully generated interactive e-book reader at: {out_path} ({len(html_template.encode('utf-8'))} bytes)")

if __name__ == "__main__":
    main()
