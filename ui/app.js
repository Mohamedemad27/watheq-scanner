'use strict';
/* Watheq Scanner — the window's interface. The host (C#) owns the files and the pages; this page shows them and asks.
   Every step is a screen with one clear thing to do, and every decision is a dialog with big, plain choices. */

// ------------------------------------------------------------------ icons (24×24 line icons)
const ICONS = {
  user: '<circle cx="12" cy="8" r="4"/><path d="M4 21c0-4.2 3.6-7 8-7s8 2.8 8 7"/>',
  folder: '<path d="M3 7.5A2.5 2.5 0 0 1 5.5 5H9l2.2 2.2h7.3A2.5 2.5 0 0 1 21 9.7v7.8a2.5 2.5 0 0 1-2.5 2.5h-13A2.5 2.5 0 0 1 3 17.5z"/>',
  file: '<path d="M14 3H7a2 2 0 0 0-2 2v14a2 2 0 0 0 2 2h10a2 2 0 0 0 2-2V8z"/><path d="M14 3v5h5"/><path d="M9 13h6M9 17h6M9 9h2"/>',
  scanner: '<rect x="3" y="12" width="18" height="8" rx="2"/><path d="M7 12V4h10v8"/><path d="M10 8h4M7 16h4"/><circle cx="17" cy="16" r=".6" fill="currentColor"/>',
  check: '<path d="M5 12.5l4.5 4.5L19 7.5"/>',
  checkCircle: '<circle cx="12" cy="12" r="9"/><path d="M8 12.5l2.8 2.8L16.5 9.5"/>',
  rotate: '<path d="M20 12a8 8 0 1 1-2.6-5.9"/><path d="M20 4v5h-5"/>',
  trash: '<path d="M4 7h16"/><path d="M10 11v6M14 11v6"/><path d="M6 7l1 12a2 2 0 0 0 2 2h6a2 2 0 0 0 2-2l1-12"/><path d="M9 7V4h6v3"/>',
  forward: '<path d="M19 12H5"/><path d="M11 6l-6 6 6 6"/>',
  back: '<path d="M5 12h14"/><path d="M13 6l6 6-6 6"/>',
  settings: '<path d="M4 6h9M17 6h3M4 12h3M11 12h9M4 18h11M19 18h1"/><circle cx="15" cy="6" r="2"/><circle cx="9" cy="12" r="2"/><circle cx="17" cy="18" r="2"/>',
  help: '<circle cx="12" cy="12" r="9"/><path d="M9.6 9.2a2.5 2.5 0 1 1 3.3 2.4c-.6.3-.9.8-.9 1.5v.4"/><path d="M12 16.8h.01"/>',
  plus: '<path d="M12 5v14M5 12h14"/>',
  x: '<path d="M6 6l12 12M18 6L6 18"/>',
  image: '<rect x="3" y="5" width="18" height="14" rx="2"/><circle cx="9" cy="10" r="1.6"/><path d="M21 16l-5-5-9 8"/>',
  stamp: '<path d="M9 3.5h6v5l2.5 2.5v3h-11v-3L9 8.5z"/><path d="M5 18h14M7 21h10"/>',
  scale: '<path d="M12 4v16M8 20h8M5 7h14"/><path d="M5 7l-2.5 6a2.8 2.8 0 0 0 5 0z"/><path d="M19 7l-2.5 6a2.8 2.8 0 0 0 5 0z"/>',
  pen: '<path d="M4 20h4L19 9a2.1 2.1 0 0 0-3-3L5 17z"/><path d="M14 8l3 3"/>',
  megaphone: '<path d="M3 10v4h4l7 4.5v-13L7 10z"/><path d="M17.5 9a4 4 0 0 1 0 6"/>',
  search: '<circle cx="11" cy="11" r="6.5"/><path d="M20 20l-4.3-4.3"/>',
  clipboard: '<rect x="5" y="4.5" width="14" height="16.5" rx="2"/><path d="M9 4.5V3h6v1.5"/><path d="M9 10h6M9 14h6M9 18h3"/>',
  handshake: '<path d="M3 16.5c2.6 0 3.6-5.5 5.6-5.5 1.6 0 1 4.6 3 4.6 1.6 0 2-2.8 3.6-2.8 1.4 0 1.8 1.9 5.8 1.9"/><path d="M3 20.5h18"/>',
  receipt: '<path d="M6 3h12v18l-3-2-3 2-3-2-3 2z"/><path d="M9 8h6M9 12h6M9 16h3"/>',
  idcard: '<rect x="3" y="5" width="18" height="14" rx="2"/><circle cx="9" cy="11" r="2"/><path d="M5.8 16.2c.5-1.4 1.7-2.1 3.2-2.1s2.7.7 3.2 2.1"/><path d="M14.5 10h4M14.5 13.5h3"/>',
  logout: '<path d="M14 4h4a2 2 0 0 1 2 2v12a2 2 0 0 1-2 2h-4"/><path d="M9 8l-4 4 4 4"/><path d="M5 12h10"/>',
  copy: '<rect x="9" y="9" width="11" height="11" rx="2"/><path d="M5 15V6a2 2 0 0 1 2-2h8"/>',
  open: '<path d="M14 4h6v6"/><path d="M20 4l-9 9"/><path d="M18 14v5a1 1 0 0 1-1 1H5a1 1 0 0 1-1-1V7a1 1 0 0 1 1-1h5"/>',
  warn: '<path d="M12 3.5l9.5 16.5h-19z"/><path d="M12 10v4.5M12 17.2h.01"/>',
  info: '<circle cx="12" cy="12" r="9"/><path d="M12 11v5.5M12 7.8h.01"/>',
  undo: '<path d="M9 14L4 9l5-5"/><path d="M4 9h10.5a5.5 5.5 0 0 1 0 11H11"/>',
  save: '<path d="M12 4v11"/><path d="M7.5 10.5L12 15l4.5-4.5"/><path d="M5 20h14"/>',
  wand: '<path d="M4 20L15 9"/><path d="M14 4v3M14 11v3M10.5 7.5h3M17.5 7.5h3"/>',
};
const ic = (name, size = 22, sw = 1.8) =>
  `<svg width="${size}" height="${size}" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="${sw}" stroke-linecap="round" stroke-linejoin="round" aria-hidden="true">${ICONS[name] || ICONS.file}</svg>`;

const TYPE_ICONS = {
  'توكيل': 'stamp', 'صحيفة دعوى': 'file', 'حكم': 'scale', 'مذكرة': 'pen', 'إعلان': 'megaphone', 'تقرير خبير': 'search',
  'محضر جلسة': 'clipboard', 'عقد': 'handshake', 'إيصال': 'receipt', 'صورة بطاقة': 'idcard',
};
const typeIcon = t => TYPE_ICONS[t] || 'file';

const esc = s => String(s == null ? '' : s).replace(/[&<>"']/g, c => ({ '&': '&amp;', '<': '&lt;', '>': '&gt;', '"': '&quot;', "'": '&#39;' }[c]));
const count = (n, one, two, few, many) => n === 1 ? one : n === 2 ? two : `${n} ${n >= 3 && n <= 10 ? few : many}`;
const pagesWord = n => count(n, 'صفحة واحدة', 'صفحتان', 'صفحات', 'صفحة');
const docsWord = n => count(n, 'مستند واحد', 'مستندان', 'مستندات', 'مستندًا');
const imagesWord = n => count(n, 'صورة واحدة', 'صورتان', 'صور', 'صورة');
const sleep = ms => new Promise(r => setTimeout(r, ms));

// ------------------------------------------------------------------ bridge to the host
const native = window.chrome && window.chrome.webview;
let reqSeq = 0;
const pendingReplies = new Map();

function call(cmd, args = {}) {
  if (!native) return Mock.call(cmd, args);
  return new Promise((resolve, reject) => {
    const id = ++reqSeq;
    pendingReplies.set(id, { resolve, reject });
    native.postMessage({ cmd, id, args });
  });
}

function onHostMessage(m) {
  if (!m || typeof m !== 'object') return;
  if (m.type === 'reply') {
    const p = pendingReplies.get(m.id);
    if (!p) return;
    pendingReplies.delete(m.id);
    if (m.ok) p.resolve(m.data); else p.reject(new Error(m.error || 'خطأ'));
  } else if (m.type === 'state') setState(m.state);
  else if (m.type === 'toast') toast(m.text, m.kind);
  else if (m.type === 'pageArrived') onPageArrived(m);
  else if (m.type === 'setupImage') onSetupImage();
  else if (m.type === 'confirmClose') confirmClose();
}
if (native) native.addEventListener('message', e => onHostMessage(e.data));

// ------------------------------------------------------------------ state
let S = null; // from the host: settings, client, pages, waitingInbox, recent
const U = { nameDraft: '', docType: '', caseText: '', docDate: '', setupOpen: false, setupOk: false, busy: false };

function setState(state) {
  const first = !S;
  S = state;
  if (first && !S.settings.setupDone) U.setupOpen = true;
  if (!S.client) { U.docType = ''; }
  render();
}

function screen() {
  if (!S) return 'loading';
  if (U.setupOpen) return 'setup';
  if (!S.client) return 'client';
  if (!U.docType && S.pages.length === 0) return 'type';
  return 'scan';
}

// ------------------------------------------------------------------ rendering
const $ = sel => document.querySelector(sel);

function render() {
  const active = document.activeElement;
  const focusId = active && active.id;
  const selStart = active && 'selectionStart' in active ? active.selectionStart : null;
  renderTop();
  renderMain();
  if (focusId) {
    const el = document.getElementById(focusId);
    if (el) {
      el.focus();
      if (selStart != null && 'setSelectionRange' in el) { try { el.setSelectionRange(selStart, selStart); } catch (e) { /* not a text input */ } }
    }
  }
}

function renderTop() {
  const sc = screen();
  const order = { client: 1, type: 2, scan: 3 };
  const cur = order[sc] || 0;
  const step = (n, label) => {
    const cls = cur > n ? 'done' : cur === n ? 'current' : '';
    return `<div class="step ${cls}"><span class="step-dot">${cur > n ? ic('check', 18, 2.6) : n}</span><span class="step-label">${label}</span></div>`;
  };
  const line = n => `<span class="step-line ${cur > n ? 'done' : ''}"></span>`;
  $('#topbar').innerHTML = `
    <div class="brand"><img src="img/seal.png" alt=""><div><div class="brand-name">وثّق</div><div class="brand-sub">المسح الضوئي للمستندات</div></div></div>
    <nav class="stepper" aria-label="الخطوات">${sc === 'setup' || sc === 'loading' ? '' :
      step(1, 'الموكل') + line(1) + step(2, 'نوع المستند') + line(2) + step(3, 'مسح الأوراق وحفظها')}</nav>
    <div class="top-actions">
      <button class="btn btn-ghost btn-sm" data-action="help" title="مساعدة">${ic('help')}<span class="lbl">مساعدة</span></button>
      <button class="btn btn-ghost btn-sm" data-action="settings" title="الإعدادات">${ic('settings')}<span class="lbl">الإعدادات</span></button>
    </div>`;
}

const seenPages = new Set(); // pages already drawn once: only a newly arrived page gets the appear animation

function renderMain() {
  const sc = screen();
  if (sc === 'loading') { $('#main').innerHTML = '<div class="loading">جارٍ التحميل…</div>'; return; }
  const stage = sc === 'setup' ? setupScreen() : sc === 'client' ? clientScreen() : sc === 'type' ? typeScreen() : scanScreen();
  if (sc === 'scan') S.pages.forEach(p => seenPages.add(p.id));
  const stageEl = $('#stage');
  const scroll = stageEl ? stageEl.scrollTop : 0;
  requestAnimationFrame(() => { const s = $('#stage'); if (s && sc === 'scan') s.scrollTop = scroll; });
  if (S.client && sc !== 'setup') {
    $('#main').innerHTML = `<div class="workspace with-client"><aside class="side">${sidePanel()}</aside>
      <section class="stage" id="stage"><div class="stage-inner">${stage}</div></section></div>`;
  } else {
    $('#main').innerHTML = `<div class="workspace"><section class="stage center" id="stage"><div class="stage-inner">${stage}</div></section></div>`;
  }
}

function clientScreen() {
  const recent = (S.recent || []).slice(0, 8);
  return `
    <div class="hero">
      <div class="hero-icon">${ic('user', 40, 1.6)}</div>
      <h1>ابدأ موكلًا جديدًا</h1>
      <p class="lead">اكتب اسم الموكل كما هو في بطاقته، ثم اضغط «ابدأ».<br>سنجهّز له ملفًا تُحفظ فيه كل أوراقه.</p>
    </div>
    <div class="card name-card">
      <input id="client-name" class="input input-xl" placeholder="مثال: أحمد محمد علي" value="${esc(U.nameDraft)}" autocomplete="off" spellcheck="false">
      <button class="btn btn-primary btn-xl" data-action="start-client">ابدأ ${ic('forward', 24, 2)}</button>
    </div>
    ${S.waitingInbox ? `<div class="note note-amber" style="max-width:760px;margin:18px auto 0">${ic('info')}
      <div>في مجلد الوارد ${imagesWord(S.waitingInbox)} من السكانر. بعد أن تبدأ الموكل سنسألك: هل هي له؟</div></div>` : ''}
    ${recent.length ? `<div class="section-title">أو أكمل ملف موكل سابق <span class="muted">(اضغط على الاسم)</span></div>
      <div class="recent-grid">${recent.map(r => `
        <button class="recent" data-action="resume" data-name="${esc(r.name)}">
          <span class="avatar">${esc(initial(r.name))}</span>
          <span><span class="recent-name">${esc(r.name)}</span><br><span class="muted small">${docsWord(r.docs)} · ${esc(r.modified)}</span></span>
        </button>`).join('')}</div>` : ''}
    <div style="height:32px"></div>`;
}

function typeScreen() {
  const cases = (S.client && S.client.cases) || [];
  return `
    <div class="step-head">
      <h1>ما نوع المستند الذي ستمسحه الآن؟</h1>
      <p class="lead">اختر نوع الورقة التي في يدك. كل مستند يُحفظ في ملف PDF واحد، مهما كان عدد ورقاته.</p>
    </div>
    <div class="card case-card">
      <div>
        <label class="field-label" for="case-text">هل يخص قضية معينة؟ <span class="muted">(اختياري)</span></label>
        <input id="case-text" class="input" placeholder="مثال: 1234 لسنة 2025 — اتركه فارغًا للتوكيل والأوراق العامة" value="${esc(U.caseText)}" autocomplete="off">
        ${cases.length ? `<div class="chips"><span class="muted small" style="align-self:center">قضايا هذا الموكل:</span>${cases.map(c =>
          `<button class="chip ${c === U.caseText ? 'on' : ''}" data-action="pick-case" data-case="${esc(c)}">${esc(c)}</button>`).join('')}
          ${U.caseText ? `<button class="chip" data-action="pick-case" data-case="">بدون قضية</button>` : ''}</div>` : ''}
      </div>
    </div>
    <div class="tiles">
      ${S.settings.types.map(t => `<button class="tile" data-action="pick-type" data-type="${esc(t)}"><span class="tile-icon">${ic(typeIcon(t), 32, 1.6)}</span>${esc(t)}</button>`).join('')}
      <button class="tile tile-other" data-action="other-type"><span class="tile-icon">${ic('plus', 32, 1.6)}</span>نوع آخر…</button>
    </div>`;
}

function scannerArt() {
  return `<svg class="scanner-art" viewBox="0 0 230 170" fill="none" aria-hidden="true">
    <g class="paper"><rect x="70" y="8" width="90" height="70" rx="4" fill="#fff" stroke="#b7c9e3" stroke-width="2"/>
      <path d="M84 26h62M84 38h62M84 50h40" stroke="#b7c9e3" stroke-width="4" stroke-linecap="round"/></g>
    <rect x="20" y="78" width="190" height="62" rx="16" fill="#2a5089"/>
    <rect x="20" y="78" width="190" height="16" rx="8" fill="#35609c"/>
    <rect x="58" y="84" width="114" height="5" rx="2.5" fill="#1d3f70"/>
    <circle cx="178" cy="118" r="7" fill="#cb961f"/><rect x="44" y="113" width="60" height="9" rx="4.5" fill="#557fbd"/>
    <rect x="34" y="140" width="162" height="10" rx="5" fill="#dce5f2"/>
  </svg>`;
}

function scanScreen() {
  const pages = S.pages;
  const n = pages.length;
  const typeLine = U.docType
    ? `<div class="doc-type">${esc(U.docType)}</div>`
    : `<div class="doc-type missing">لم تختر نوع المستند بعد</div>`;
  const caseLine = U.caseText ? `القضية: ${esc(U.caseText)}` : 'أوراق عامة (بدون قضية)';
  const body = n === 0 ? `
      <div class="card empty-scan">
        ${scannerArt()}
        <h2>ضع الورقة الأولى في السكانر</h2>
        <p class="lead">ثم اضغط زر المسح في برنامج السكانر. ستظهر الورقة هنا وحدها خلال ثوانٍ.<br>امسح كل ورقات هذا المستند واحدة بعد الأخرى.</p>
        <div class="waiting-line"><span class="pulse"></span> في انتظار الورقة من السكانر…</div>
      </div>` : `
      <div class="pages">
        ${pages.map((p, i) => `
          <div class="page ${seenPages.has(p.id) ? '' : 'new'}" data-id="${p.id}">
            <div class="page-img" data-action="view-page" data-id="${p.id}" title="اضغط لتكبير الصفحة">
              <img src="${p.thumb}" alt="صفحة ${i + 1}"><span class="page-num">${i + 1}</span>
            </div>
            <div class="page-foot">
              <span class="label">صفحة ${i + 1}</span>
              <button class="btn btn-icon" data-action="rotate-page" data-id="${p.id}" title="تدوير الصفحة">${ic('rotate', 20)}</button>
              <button class="btn btn-icon del" data-action="delete-page" data-id="${p.id}" title="حذف الصفحة">${ic('trash', 20)}</button>
            </div>
          </div>`).join('')}
        <div class="page waiting"><span class="pulse"></span>ضع الورقة التالية في السكانر<br><span class="muted small">أو اضغط «انتهيت» بالأسفل إن انتهت ورقات المستند</span></div>
      </div>`;
  return `
    <div class="doc-head">
      <div class="card doc-chip">
        <span class="tile-icon sm">${ic(typeIcon(U.docType), 28, 1.6)}</span>
        <div style="flex:1">${typeLine}<div class="muted small">${caseLine}</div></div>
        <button class="btn btn-light btn-sm" data-action="change-type">${ic('undo', 18)} ${U.docType ? 'تغيير النوع' : 'اختر النوع'}</button>
      </div>
      <div class="doc-tools">
        <button class="btn btn-light" data-action="scan" title="المسح مباشرة من السكانر عبر Windows">${ic('scanner')} مسح مباشر <span class="kbd">F5</span></button>
        <button class="btn btn-light" data-action="add-files">${ic('image')} إضافة صور من الجهاز</button>
      </div>
    </div>
    ${body}
    <div class="action-bar">
      <div class="summary">${n ? `<b>${pagesWord(n)}</b> في هذا المستند` : 'لم تصل أي ورقة بعد'}</div>
      <button class="btn btn-light danger" data-action="discard" ${n ? '' : 'disabled'}>${ic('x', 20)} إلغاء المستند</button>
      <button class="btn btn-success btn-xl" data-action="save" ${n ? '' : 'disabled'}>${ic('check', 24, 2.4)} انتهيت — احفظ المستند</button>
    </div>`;
}

function sidePanel() {
  const c = S.client;
  return `
    <div class="client-top">
      <span class="avatar lg">${esc(initial(c.name))}</span>
      <div><div class="muted small">الموكل الحالي</div><div class="client-name">${esc(c.name)}</div></div>
    </div>
    <div class="stats">
      <div class="stat"><b>${c.docs.length}</b><span>مستند محفوظ</span></div>
      <div class="stat"><b>${c.totalPages}</b><span>صفحة</span></div>
    </div>
    <div class="side-title">المستندات المحفوظة</div>
    <div class="doc-list">
      ${c.docs.length ? c.docs.slice().reverse().map(d => `
        <button class="doc-item" data-action="open-doc" data-number="${d.number}" title="اضغط لفتح الملف">
          <span class="doc-no">${String(d.number).padStart(2, '0')}</span>
          <span style="flex:1"><span class="t">${esc(d.type)}</span><br><span class="s">${d.case ? 'القضية: ' + esc(d.case) + ' · ' : ''}${pagesWord(d.pages)}</span></span>
          ${ic('open', 18)}
        </button>`).join('') : `<div class="doc-empty">لم يُحفظ أي مستند بعد.<br>المستندات التي تحفظها تظهر هنا.</div>`}
    </div>
    <div class="side-actions">
      <button class="btn btn-ghost" data-action="open-client-folder">${ic('folder')} فتح مجلد الموكل</button>
      <button class="btn btn-light danger btn-block" data-action="finish-client">${ic('logout')} انتهيت من هذا الموكل</button>
    </div>`;
}

function setupScreen() {
  const inbox = S.settings.inbox;
  return `
    <div class="hero compact">
      <div class="hero-icon">${ic('wand', 32, 1.6)}</div>
      <h1>أهلًا بك! خطوة واحدة قبل البدء</h1>
      <p class="lead">نربط برنامج السكانر بهذا البرنامج مرة واحدة فقط، وبعدها يعمل كل شيء تلقائيًا.</p>
    </div>
    <div class="setup-steps">
      <div class="card setup-step"><span class="setup-no">1</span><div style="flex:1">
        <h3>افتح برنامج السكانر المستخدم في المكتب</h3>
        <div class="muted">البرنامج الذي تضغط فيه عادة زر «Scan» أو «مسح».</div></div></div>
      <div class="card setup-step"><span class="setup-no">2</span><div style="flex:1">
        <h3>اجعل مكان حفظ الصور هو هذا المجلد</h3>
        <div class="muted">في إعدادات برنامج السكانر ابحث عن «Save to» أو «Destination» أو «مكان الحفظ»، والصق هذا المسار:</div>
        <div class="path-box"><code>${pathHtml(inbox)}</code>
          <button class="btn btn-light btn-sm" data-action="copy-inbox">${ic('copy', 18)} نسخ المسار</button>
          <button class="btn btn-light btn-sm" data-action="open-inbox">${ic('folder', 18)} فتح المجلد</button></div>
        <div class="muted small" style="margin-top:8px">ونوع الملف: PNG أو JPG — والدقة: 200 أو 300 DPI.</div></div></div>
      <div class="card setup-step"><span class="setup-no">3</span><div style="flex:1">
        <h3>امسح أي ورقة للتجربة</h3>
        <div class="muted">لن تُحفظ في ملف أي موكل. نريد فقط أن نتأكد أن الصورة تصل إلى هنا (انظر أسفل الشاشة).</div>
        ${U.setupOk ? '' : `<div style="margin-top:10px"><button class="btn btn-light btn-sm" data-action="scan">${ic('scanner', 18)} أو جرّب المسح المباشر من هنا</button></div>`}
      </div></div>
    </div>
    <div class="action-bar" style="margin-top:22px">
      <div class="summary">${U.setupOk
        ? `<div class="setup-status ok inline">${ic('checkCircle', 28)} ممتاز! وصلت الورقة التجريبية — السكانر مربوط بالبرنامج.</div>`
        : `<div class="setup-status wait inline"><span class="spinner"></span> في انتظار الورقة التجريبية من السكانر…</div>`}</div>
      ${U.setupOk ? '' : '<button class="btn btn-light" data-action="setup-skip">تخطي الآن</button>'}
      <button class="btn ${U.setupOk ? 'btn-success' : 'btn-primary'} btn-xl" data-action="setup-done" ${U.setupOk ? '' : 'disabled'}>${ic('check', 24, 2.4)} ابدأ العمل</button>
    </div>`;
}

/** A Windows path, left to right, each folder name isolated so Arabic names never swap places. */
function pathHtml(p) {
  return `<span dir="ltr" class="path">${String(p || '').split('\\').map(s => `<bdi>${esc(s)}</bdi>`).join('<span class="sep">\\</span>')}</span>`;
}

function initial(name) {
  const t = String(name || '').trim();
  return t ? t[0] : '؟';
}

// ------------------------------------------------------------------ dialogs
/** Opens a dialog and resolves with the index of the button/choice pressed (Escape = the last one). */
function dialog({ icon = 'question', title, text = '', html = '', choices = null, buttons = null, wide = false, full = false, onOpen = null }) {
  return new Promise(resolve => {
    const root = $('#modal-root');
    const iconName = { info: 'info', question: 'help', success: 'checkCircle', warn: 'warn', danger: 'trash' }[icon] || icon;
    const choiceHtml = choices ? `<div class="choices">${choices.map((c, i) => `
      <button class="choice ${c.kind || ''}" data-i="${i}">
        <span class="ci">${ic(c.icon || 'forward', 26)}</span>
        <span><span class="cl">${esc(c.label)}</span>${c.desc ? `<span class="cd" style="display:block">${esc(c.desc)}</span>` : ''}</span>
        <span class="arrow">${ic('forward', 22)}</span>
      </button>`).join('')}</div>` : '';
    const buttonHtml = buttons ? `<div class="modal-actions">${buttons.map((b, i) =>
      `<button class="btn ${b.kind || 'btn-light'} ${b.big ? 'btn-xl' : ''}" data-i="${i}">${b.icon ? ic(b.icon) : ''}${esc(b.label)}</button>`).join('')}</div>` : '';
    const el = document.createElement('div');
    el.className = 'overlay';
    el.innerHTML = `<div class="modal ${wide ? 'wide' : ''} ${full ? 'full' : ''}" role="dialog" aria-modal="true">
      ${full ? '' : `<div class="modal-icon ${icon}">${ic(iconName, 32, 1.8)}</div>`}
      ${title ? `<h2>${esc(title)}</h2>` : ''}${text ? `<div class="text">${text}</div>` : ''}
      ${html ? `<div class="modal-body">${html}</div>` : ''}${choiceHtml}${buttonHtml}</div>`;
    const total = (choices || buttons || []).length;
    const close = i => {
      document.removeEventListener('keydown', onKey, true);
      el.remove();
      resolve(i);
    };
    const onKey = e => {
      if (e.key === 'Escape') { e.preventDefault(); e.stopPropagation(); close(total ? total - 1 : -1); }
    };
    el.addEventListener('click', e => {
      const b = e.target.closest('[data-i]');
      if (b && !b.closest('[data-local]')) close(+b.dataset.i);
    });
    document.addEventListener('keydown', onKey, true);
    root.appendChild(el);
    el.close = close;
    const firstChoice = el.querySelector('.choice, .modal-actions .btn');
    if (onOpen) onOpen(el); else if (firstChoice) firstChoice.focus();
  });
}

const closeAllDialogs = () => document.querySelectorAll('#modal-root .overlay').forEach(o => o.close && o.close(-1));

function toast(text, kind = '') {
  // one notice at a time: a new one replaces the old, so they never pile up over the buttons
  document.querySelectorAll('#toasts .toast').forEach(t => t.remove());
  const el = document.createElement('div');
  el.className = `toast ${kind}`;
  el.innerHTML = `${ic(kind === 'success' ? 'checkCircle' : kind === 'error' || kind === 'warn' ? 'warn' : 'info', 22)}<span>${esc(text)}</span>`;
  $('#toasts').appendChild(el);
  setTimeout(() => { el.classList.add('out'); setTimeout(() => el.remove(), 350); }, 3600);
}

async function showError(e, hint) {
  await dialog({ icon: 'warn', title: 'حدثت مشكلة', text: esc(e && e.message ? e.message : String(e)) + (hint ? '\n\n' + esc(hint) : ''),
    buttons: [{ label: 'حسنًا', kind: 'btn-primary' }] });
}

// ------------------------------------------------------------------ flows
async function startClient(name, force = false) {
  name = String(name || '').replace(/\s+/g, ' ').trim();
  const input = $('#client-name');
  if (!name) {
    if (input) { input.classList.remove('shake'); void input.offsetWidth; input.classList.add('shake'); input.focus(); }
    toast('اكتب اسم الموكل أولًا', 'warn');
    return;
  }
  let r;
  try { r = await call('startClient', { name, force }); } catch (e) { return showError(e); }
  if (r.exists) {
    const i = await dialog({
      icon: 'question', title: 'يوجد ملف بنفس الاسم',
      text: `في الأرشيف ملف باسم <b>«${esc(name)}»</b> ${r.docs ? `فيه ${docsWord(r.docs)}` : 'لم يُحفظ فيه شيء بعد'}.\nهل هو نفس الشخص؟`,
      choices: [
        { label: 'نعم، نفس الموكل', desc: 'أكمل في ملفه وأضف إليه أوراقًا جديدة', icon: 'user', kind: 'primary' },
        { label: 'لا، شخص آخر بنفس الاسم', desc: 'سأعدّل الاسم وأضيف ما يميّزه (اسم الجد أو المدينة)', icon: 'pen' },
      ],
    });
    if (i === 0) return startClient(name, true);
    const el = $('#client-name');
    if (el) { el.focus(); el.select(); }
    return;
  }
  U.nameDraft = '';
  U.docType = '';
  U.caseText = '';
  U.docDate = '';
  if (r.pending) {
    const i = await dialog({
      icon: 'info', title: 'وصلت صور قبل بدء الموكل',
      text: `في مجلد الوارد <b>${imagesWord(r.pending)}</b> وصلت من السكانر قبل أن تبدأ هذا الموكل.\nهل هي من أوراق <b>«${esc(r.name)}»</b>؟`,
      choices: [
        { label: 'نعم، أضفها إلى المستند الأول', desc: 'ستظهر كصفحات بعد اختيار نوع المستند', icon: 'check', kind: 'primary' },
        { label: 'لا، ليست له', desc: 'تُنقل جانبًا إلى مجلد «_مستبعد» ولا تضيع', icon: 'x' },
      ],
    });
    try { await call('adoptPending', { accept: i === 0 }); } catch (e) { showError(e); }
  }
  toast(`بدأنا ملف «${r.name}»`, 'success');
}

function pickType(t) {
  U.docType = t;
  const c = $('#case-text');
  if (c) U.caseText = c.value.replace(/\s+/g, ' ').trim();
  const d = $('#doc-date');
  if (d) U.docDate = d.value;
  render();
}

async function otherType() {
  let value = '';
  const i = await dialog({
    icon: 'pen', title: 'اكتب نوع المستند', text: 'مثال: شهادة وفاة، خطاب، صورة شيك…',
    html: `<input id="other-type-input" class="input input-xl" autocomplete="off" placeholder="نوع المستند">`,
    buttons: [{ label: 'متابعة', kind: 'btn-primary', big: true }, { label: 'رجوع' }],
    onOpen: el => {
      const inp = el.querySelector('#other-type-input');
      inp.focus();
      inp.addEventListener('input', () => { value = inp.value; });
      inp.addEventListener('keydown', e => { if (e.key === 'Enter') el.close(0); });
    },
  });
  value = value.replace(/\s+/g, ' ').trim();
  if (i === 0 && value) pickType(value);
}

async function chooseTypeDialog() {
  const types = S.settings.types;
  return new Promise(resolve => {
    dialog({
      icon: 'question', title: 'ما نوع هذا المستند؟', text: 'اختر النوع قبل الحفظ، ليُسمّى الملف به.', wide: true,
      html: `<div class="tiles" data-local>${types.map(t => `<button class="tile" data-type="${esc(t)}"><span class="tile-icon">${ic(typeIcon(t), 28, 1.6)}</span>${esc(t)}</button>`).join('')}</div>`,
      buttons: [{ label: 'رجوع' }],
      onOpen: el => el.querySelectorAll('.tile').forEach(b => b.addEventListener('click', () => { U.docType = b.dataset.type; el.close(-2); })),
    }).then(i => resolve(i === -2 ? U.docType : ''));
  });
}

async function saveDocument(thenClose = false) {
  if (!S.pages.length || U.busy) return false;
  if (!U.docType) {
    const t = await chooseTypeDialog();
    if (!t) return false;
    render();
  }
  U.busy = true;
  let r;
  try {
    r = await call('saveDocument', { type: U.docType, case: U.caseText, date: U.docDate });
  } catch (e) {
    U.busy = false;
    await showError(e);
    return false;
  }
  U.busy = false;
  const savedType = U.docType;
  U.docType = '';
  U.docDate = '';
  render();
  if (r.sizeMB > 100) {
    await dialog({ icon: 'warn', title: 'الملف كبير', text: `حجم الملف ${r.sizeMB} ميغابايت، أكبر من حد الرفع في وثّق (100 ميغابايت).\nيُفضّل تقسيم هذا المستند إلى ملفين.`, buttons: [{ label: 'حسنًا', kind: 'btn-primary' }] });
  }
  if (thenClose) return true;
  const i = await dialog({
    icon: 'success', title: 'تم حفظ المستند',
    text: `<b>«${esc(savedType)}»</b> — ${pagesWord(r.pages)}\n<span class="small">اسم الملف: <bdi>${esc(String(r.file).replace(/\.pdf$/i, ''))}</bdi></span>`,
    choices: [
      { label: 'مستند آخر لنفس الموكل', desc: `استمر في أوراق «${S.client ? S.client.name : ''}»`, icon: 'plus', kind: 'primary' },
      { label: 'انتهيت من هذا الموكل', desc: 'أغلق ملفه وابدأ موكلًا جديدًا', icon: 'logout' },
    ],
  });
  if (i === 1) await finishClient();
  return true;
}

async function discardDocument() {
  const n = S.pages.length;
  const i = await dialog({
    icon: 'danger', title: 'إلغاء هذا المستند؟',
    text: `ستُزال ${pagesWord(n)} من الشاشة ولن يُحفظ شيء.\nالصور لا تضيع: تُنقل إلى مجلد «_مستبعد» داخل مجلد الوارد.`,
    buttons: [{ label: 'نعم، ألغِ المستند', kind: 'btn-danger' }, { label: 'تراجع' }],
  });
  if (i !== 0) return;
  try { await call('discardDocument'); } catch (e) { return showError(e); }
  toast('أُلغي المستند');
}

async function finishClient() {
  if (S.pages.length) {
    const i = await dialog({
      icon: 'warn', title: 'المستند الحالي لم يُحفظ',
      text: `فيه ${pagesWord(S.pages.length)} لم تُحفظ بعد.`,
      choices: [
        { label: 'احفظه أولًا', desc: 'ثم أنهِ ملف الموكل', icon: 'save', kind: 'primary' },
        { label: 'احذف صفحاته', desc: 'تُنقل الصور إلى «_مستبعد»', icon: 'trash', kind: 'danger' },
        { label: 'رجوع', desc: 'أكمل المسح', icon: 'undo' },
      ],
    });
    if (i === 2 || i < 0) return;
    if (i === 0 && !(await saveDocument(true))) return;
    if (i === 1) { try { await call('discardDocument'); } catch (e) { return showError(e); } }
  }
  let r;
  try { r = await call('finishClient'); } catch (e) { return showError(e); }
  U.docType = ''; U.caseText = ''; U.docDate = '';
  const i = await dialog({
    icon: 'success', title: `انتهى ملف «${r.name}»`,
    text: r.docs ? `حُفظ له <b>${docsWord(r.docs)}</b> ${r.docs === 1 ? 'فيه' : 'فيها'} <b>${pagesWord(r.pages)}</b>.` : 'لم يُحفظ له أي مستند هذه المرة.',
    choices: [
      { label: 'ابدأ موكلًا جديدًا', desc: 'اكتب اسم الموكل التالي', icon: 'user', kind: 'primary' },
      { label: 'افتح مجلده', desc: 'لرؤية ملفات PDF التي حُفظت', icon: 'folder' },
    ],
  });
  if (i === 1) call('openPath', { path: r.folder });
  setTimeout(() => { const el = $('#client-name'); if (el) el.focus(); }, 50);
}

async function deletePage(id) {
  const idx = S.pages.findIndex(p => p.id === id);
  if (idx < 0) return;
  const i = await dialog({
    icon: 'danger', title: `حذف الصفحة ${idx + 1}؟`, text: 'مثلًا لو مُسحت مرتين أو بالخطأ. صورتها تُنقل إلى «_مستبعد» ولا تضيع.',
    html: `<div style="text-align:center"><img src="${S.pages[idx].thumb}" style="max-height:200px;border-radius:8px;box-shadow:var(--sh-md)"></div>`,
    buttons: [{ label: 'نعم، احذف الصفحة', kind: 'btn-danger' }, { label: 'تراجع' }],
  });
  if (i === 0) { try { await call('removePage', { id }); } catch (e) { showError(e); } }
}

async function viewPage(id) {
  let current = id;
  const show = async el => {
    const idx = S.pages.findIndex(p => p.id === current);
    if (idx < 0) { el.close(-1); return; }
    el.querySelector('.viewer-title').textContent = `صفحة ${idx + 1} من ${S.pages.length}`;
    el.querySelector('[data-v=prev]').disabled = idx === 0;
    el.querySelector('[data-v=next]').disabled = idx === S.pages.length - 1;
    el.querySelector('[data-v=earlier]').disabled = idx === 0;
    el.querySelector('[data-v=later]').disabled = idx === S.pages.length - 1;
    const img = el.querySelector('.viewer-img img');
    img.style.opacity = .35;
    try { img.src = await call('preview', { id: current }); } catch (e) { /* keep the old image */ }
    img.style.opacity = 1;
  };
  await dialog({
    full: true,
    html: `<div class="viewer">
      <div class="viewer-img"><img alt=""></div>
      <div class="viewer-side" data-local>
        <h2 class="viewer-title"></h2>
        <button class="btn btn-light" data-v="rotate">${ic('rotate')} تدوير الصفحة</button>
        <button class="btn btn-light" data-v="earlier">${ic('back')} تقديم الصفحة</button>
        <button class="btn btn-light" data-v="later">${ic('forward')} تأخير الصفحة</button>
        <button class="btn btn-light danger" data-v="delete">${ic('trash')} حذف الصفحة</button>
        <div style="flex:1"></div>
        <div style="display:flex;gap:8px">
          <button class="btn btn-light" style="flex:1" data-v="prev" title="الصفحة السابقة">${ic('back')}</button>
          <button class="btn btn-light" style="flex:1" data-v="next" title="الصفحة التالية">${ic('forward')}</button>
        </div>
        <button class="btn btn-primary btn-xl" data-v="close">إغلاق</button>
      </div></div>`,
    onOpen: el => {
      show(el);
      el.addEventListener('click', async e => {
        const b = e.target.closest('[data-v]');
        if (!b || b.disabled) return;
        const v = b.dataset.v;
        const idx = S.pages.findIndex(p => p.id === current);
        if (v === 'close') return el.close(-1);
        if (v === 'prev' && idx > 0) current = S.pages[idx - 1].id;
        if (v === 'next' && idx < S.pages.length - 1) current = S.pages[idx + 1].id;
        if (v === 'rotate') await call('rotatePage', { id: current });
        if (v === 'earlier') await call('movePage', { id: current, delta: -1 });
        if (v === 'later') await call('movePage', { id: current, delta: 1 });
        if (v === 'delete') { el.close(-1); return deletePage(current); }
        await sleep(30);
        show(el);
      });
      const onArrow = e => {
        if (!document.body.contains(el)) { document.removeEventListener('keydown', onArrow); return; }
        if (e.key === 'ArrowLeft') el.querySelector('[data-v=next]').click();
        if (e.key === 'ArrowRight') el.querySelector('[data-v=prev]').click();
      };
      document.addEventListener('keydown', onArrow);
    },
  });
}

async function scan() {
  if (U.busy) return;
  U.busy = true;
  toast('جارٍ تشغيل السكانر…');
  try {
    const r = await call('scan');
    if (r && r.count) toast(`تم مسح ${pagesWord(r.count)}`, 'success');
  } catch (e) {
    await dialog({
      icon: 'warn', title: 'لم ينجح المسح المباشر', text: esc(e.message) +
        '\n\nلا مشكلة: امسح من برنامج السكانر نفسه، مع حفظ الصور في مجلد الوارد، وستظهر هنا تلقائيًا.',
      buttons: [{ label: 'حسنًا', kind: 'btn-primary' }, { label: 'افتح معالج ربط السكانر' }],
    }).then(i => { if (i === 1) openSetup(); });
  } finally {
    U.busy = false;
  }
}

function onPageArrived(m) {
  if (screen() === 'scan' || screen() === 'type') toast(m.count > 1 ? `وصلت ${pagesWord(m.count)} من السكانر` : 'وصلت ورقة من السكانر', 'success');
  // just enough to show the newest page, never past it
  setTimeout(() => {
    const cards = document.querySelectorAll('.page:not(.waiting)');
    if (cards.length) cards[cards.length - 1].scrollIntoView({ behavior: 'smooth', block: 'nearest' });
  }, 80);
}

function openSetup() {
  closeAllDialogs();
  U.setupOpen = true;
  U.setupOk = false;
  call('setupMode', { on: true }).catch(() => {});
  render();
}

function onSetupImage() {
  if (!U.setupOpen) return;
  U.setupOk = true;
  render();
  toast('وصلت الورقة التجريبية', 'success');
}

async function closeSetup(done) {
  U.setupOpen = false;
  try {
    await call('setupMode', { on: false });
    if (done) await call('setupDone');
  } catch (e) { /* not important */ }
  render();
}

async function showHelp() {
  await dialog({
    icon: 'info', title: 'كيف أستخدم البرنامج؟', wide: true,
    html: `<ul class="help-list">
      <li><span class="setup-no">1</span><div><b>اكتب اسم الموكل</b> واضغط «ابدأ». يُنشأ له مجلد باسمه.</div></li>
      <li><span class="setup-no">2</span><div><b>اختر نوع المستند</b> الذي في يدك (توكيل، صحيفة دعوى، حكم…)، واكتب رقم القضية إن وُجد.</div></li>
      <li><span class="setup-no">3</span><div><b>امسح ورقات المستند</b> واحدة بعد الأخرى من برنامج السكانر. كل ورقة تظهر هنا وحدها.</div></li>
      <li><span class="setup-no">4</span><div>اضغط <b>«انتهيت — احفظ المستند»</b>. يُحفظ المستند كله في ملف PDF واحد.</div></li>
      <li><span class="setup-no">5</span><div>كرّر لكل مستند، ثم اضغط <b>«انتهيت من هذا الموكل»</b> وابدأ التالي.</div></li>
    </ul>
    <div class="note note-ink" style="margin-top:20px">${ic('info')}<div>ورقة مقلوبة؟ اضغط ${ic('rotate', 18)} تحتها. ورقة مكررة؟ اضغط ${ic('trash', 18)}. اضغط على أي ورقة لتكبيرها.</div></div>
    <div class="muted small" style="margin-top:14px">اختصارات: <span class="kbd">Enter</span> بعد كتابة الاسم · <span class="kbd">F5</span> مسح مباشر · <span class="kbd">Ctrl+S</span> حفظ المستند</div>`,
    buttons: [{ label: 'فهمت', kind: 'btn-primary', big: true }, { label: 'معالج ربط السكانر', icon: 'wand' }],
  }).then(i => { if (i === 1) openSetup(); });
}

async function showSettings() {
  const st = S.settings;
  const draft = { archive: st.archive, inbox: st.inbox, jpegQuality: st.jpegQuality, scanDpi: st.scanDpi, grayscale: st.grayscale, keepOriginals: st.keepOriginals, types: st.types.slice() };
  const typesHtml = () => draft.types.map((t, i) => `<span class="chip">${esc(t)}<button class="btn-icon" style="border:0;background:none;cursor:pointer;width:22px;height:22px;display:grid;place-items:center" data-rm="${i}" title="حذف">${ic('x', 16)}</button></span>`).join('');
  const i = await dialog({
    icon: 'settings', title: 'الإعدادات', wide: true,
    html: `<div class="settings-grid" data-local>
      <div class="settings-row"><div><label class="field-label">مجلد الأرشيف <span class="muted">(تُحفظ فيه ملفات الموكلين)</span></label>
        <div class="path-box" style="margin:0"><code id="set-archive">${pathHtml(draft.archive)}</code></div></div>
        <button class="btn btn-light" data-browse="archive" ${S.client ? 'disabled title="أنهِ الموكل الحالي أولًا"' : ''}>${ic('folder')} تغيير</button></div>
      <div class="settings-row"><div><label class="field-label">مجلد الوارد <span class="muted">(يحفظ فيه برنامج السكانر الصور)</span></label>
        <div class="path-box" style="margin:0"><code id="set-inbox">${pathHtml(draft.inbox)}</code></div></div>
        <button class="btn btn-light" data-browse="inbox">${ic('folder')} تغيير</button></div>
      <div style="display:grid;grid-template-columns:1fr 1fr;gap:12px">
        <label class="toggle"><input type="checkbox" id="set-gray" ${draft.grayscale ? 'checked' : ''}><span>حفظ الصفحات بالأبيض والأسود (رمادي)</span></label>
        <label class="toggle"><input type="checkbox" id="set-keep" ${draft.keepOriginals ? 'checked' : ''}><span>الاحتفاظ بصور السكانر الأصلية</span></label>
      </div>
      <div style="display:grid;grid-template-columns:1fr 1fr;gap:12px">
        <div><label class="field-label" for="set-quality">جودة الصور داخل PDF</label>
          <select id="set-quality" class="input">${[60, 70, 80, 90].map(q => `<option value="${q}" ${q === draft.jpegQuality ? 'selected' : ''}>${q === 80 ? '80 (مُستحسن)' : q}</option>`).join('')}</select></div>
        <div><label class="field-label" for="set-dpi">دقة المسح المباشر</label>
          <select id="set-dpi" class="input">${[150, 200, 300].map(d => `<option value="${d}" ${d === draft.scanDpi ? 'selected' : ''}>${d} DPI${d === 200 ? ' (مُستحسن)' : ''}</option>`).join('')}</select></div>
      </div>
      <div><label class="field-label">أنواع المستندات</label>
        <div class="type-editor" id="type-editor">${typesHtml()}</div>
        <div style="display:flex;gap:8px;margin-top:10px"><input id="new-type" class="input" placeholder="نوع جديد…" style="height:46px"><button class="btn btn-light btn-sm" id="add-type" style="height:46px">${ic('plus', 18)} إضافة</button></div></div>
      <button class="btn btn-light" data-setup>${ic('wand')} معالج ربط السكانر</button>
    </div>`,
    buttons: [{ label: 'حفظ الإعدادات', kind: 'btn-primary', big: true }, { label: 'إلغاء' }],
    onOpen: el => {
      const refreshTypes = () => { el.querySelector('#type-editor').innerHTML = typesHtml(); };
      el.addEventListener('click', async e => {
        const rm = e.target.closest('[data-rm]');
        if (rm) { draft.types.splice(+rm.dataset.rm, 1); refreshTypes(); return; }
        const br = e.target.closest('[data-browse]');
        if (br && !br.disabled) {
          const which = br.dataset.browse;
          const p = await call('browseFolder', { current: draft[which] }).catch(() => null);
          if (p) { draft[which] = p; el.querySelector('#set-' + which).innerHTML = pathHtml(p); }
          return;
        }
        if (e.target.closest('[data-setup]')) { el.close(-1); openSetup(); }
      });
      const add = () => {
        const inp = el.querySelector('#new-type');
        const v = inp.value.replace(/\s+/g, ' ').trim();
        if (v && !draft.types.includes(v)) { draft.types.push(v); refreshTypes(); }
        inp.value = '';
        inp.focus();
      };
      el.querySelector('#add-type').addEventListener('click', add);
      el.querySelector('#new-type').addEventListener('keydown', e => { if (e.key === 'Enter') add(); });
      el.addEventListener('change', () => {
        draft.grayscale = el.querySelector('#set-gray').checked;
        draft.keepOriginals = el.querySelector('#set-keep').checked;
        draft.jpegQuality = +el.querySelector('#set-quality').value;
        draft.scanDpi = +el.querySelector('#set-dpi').value;
      });
    },
  });
  if (i !== 0) return;
  if (!draft.types.length) { toast('يجب أن يبقى نوع واحد على الأقل', 'warn'); return; }
  try {
    await call('saveSettings', draft);
    toast('حُفظت الإعدادات', 'success');
  } catch (e) { showError(e); }
}

async function confirmClose() {
  const i = await dialog({
    icon: 'warn', title: 'المستند الحالي لم يُحفظ',
    text: `فيه ${pagesWord(S.pages.length)}. ماذا تريد قبل الإغلاق؟`,
    choices: [
      { label: 'احفظه ثم أغلق البرنامج', icon: 'save', kind: 'primary' },
      { label: 'أغلق دون حفظ', desc: 'تبقى الصور في مجلد الوارد، وتظهر في المرة القادمة', icon: 'logout' },
      { label: 'رجوع', icon: 'undo' },
    ],
  });
  if (i === 0) { if (await saveDocument(true)) call('closeApp', { force: true }); }
  else if (i === 1) call('closeApp', { force: true });
}

// ------------------------------------------------------------------ events
document.addEventListener('click', e => {
  if (e.target.closest('#modal-root')) return;
  const b = e.target.closest('[data-action]');
  if (!b || b.disabled) return;
  const a = b.dataset.action;
  switch (a) {
    case 'start-client': startClient(($('#client-name') || {}).value); break;
    case 'resume': startClient(b.dataset.name, true); break;
    case 'pick-type': pickType(b.dataset.type); break;
    case 'other-type': otherType(); break;
    case 'pick-case': U.caseText = b.dataset.case; render(); break;
    case 'change-type': U.docType = ''; if (!S.pages.length) render(); else chooseTypeDialog().then(() => render()); break;
    case 'scan': scan(); break;
    case 'add-files': call('addFiles').catch(showError); break;
    case 'save': saveDocument(); break;
    case 'discard': discardDocument(); break;
    case 'rotate-page': call('rotatePage', { id: +b.dataset.id }).catch(showError); break;
    case 'delete-page': deletePage(+b.dataset.id); break;
    case 'view-page': viewPage(+b.dataset.id); break;
    case 'open-doc': call('openDocument', { number: +b.dataset.number }).catch(showError); break;
    case 'open-client-folder': call('openFolder', { which: 'client' }).catch(showError); break;
    case 'finish-client': finishClient(); break;
    case 'help': showHelp(); break;
    case 'settings': showSettings(); break;
    case 'copy-inbox': call('copyText', { text: S.settings.inbox }).then(() => toast('نُسخ المسار — الصقه في برنامج السكانر', 'success')); break;
    case 'open-inbox': call('openFolder', { which: 'inbox' }); break;
    case 'setup-skip': closeSetup(false); break;
    case 'setup-done': closeSetup(true); break;
  }
});

document.addEventListener('input', e => {
  if (e.target.id === 'client-name') U.nameDraft = e.target.value;
  if (e.target.id === 'case-text') U.caseText = e.target.value;
  if (e.target.id === 'doc-date') U.docDate = e.target.value;
});

document.addEventListener('keydown', e => {
  if (document.querySelector('#modal-root .overlay')) return;
  if (e.key === 'Enter' && e.target.id === 'client-name') { e.preventDefault(); startClient(e.target.value); }
  if (e.key === 'F5') { e.preventDefault(); if (screen() === 'scan' || screen() === 'type') scan(); }
  if (e.key === 's' && e.ctrlKey) { e.preventDefault(); if (screen() === 'scan' && S.pages.length) saveDocument(); }
});
document.addEventListener('contextmenu', e => { if (!e.target.closest('input, textarea')) e.preventDefault(); });

// ------------------------------------------------------------------ demo hooks (used by the host's --snapshot)
window.__demo = async step => {
  closeAllDialogs();
  if (step === 'type') { U.docType = ''; render(); }
  if (step === 'scan') { U.docType = 'صحيفة دعوى'; U.caseText = '1234 لسنة 2025'; render(); }
  if (step === 'saved') {
    dialog({ icon: 'success', title: 'تم حفظ المستند', text: '<b>«توكيل»</b> — صفحتان\n<span class="small">02 - توكيل.pdf</span>',
      choices: [{ label: 'مستند آخر لنفس الموكل', desc: 'استمر في أوراق «أحمد محمد علي»', icon: 'plus', kind: 'primary' },
        { label: 'انتهيت من هذا الموكل', desc: 'أغلق ملفه وابدأ موكلًا جديدًا', icon: 'logout' }] });
  }
  if (step === 'setup') { U.setupOpen = true; U.setupOk = false; render(); }
  if (step === 'client') { U.setupOpen = false; render(); }
  return true;
};

// ------------------------------------------------------------------ mock host (only when opened in a normal browser)
const Mock = (() => {
  if (native) return null;
  const st = {
    settings: { archive: 'D:\\مكتب\\الأرشيف', inbox: 'D:\\مكتب\\وارد السكانر', jpegQuality: 80, scanDpi: 200, grayscale: false, keepOriginals: true, setupDone: true,
      types: ['توكيل', 'صحيفة دعوى', 'حكم', 'مذكرة', 'إعلان', 'تقرير خبير', 'محضر جلسة', 'عقد', 'إيصال', 'صورة بطاقة', 'مستند آخر'] },
    client: null, pages: [], waitingInbox: 0,
    recent: [{ name: 'محمود حسن إبراهيم', docs: 5, modified: '2026-12-09' }, { name: 'سعاد عبد الرحمن', docs: 2, modified: '2026-12-08' }, { name: 'شركة النيل للتجارة', docs: 11, modified: '2026-12-02' }],
  };
  let nextId = 1;
  const big = {};
  const draw = (w, h, n, rot) => {
    const c = document.createElement('canvas');
    const sideways = rot === 90 || rot === 270;
    c.width = sideways ? h : w; c.height = sideways ? w : h;
    const g = c.getContext('2d');
    g.translate(c.width / 2, c.height / 2); g.rotate(rot * Math.PI / 180); g.translate(-w / 2, -h / 2);
    g.fillStyle = '#fff'; g.fillRect(0, 0, w, h);
    g.fillStyle = '#222'; g.textAlign = 'center'; g.direction = 'rtl';
    g.font = `bold ${w / 14}px sans-serif`; g.fillText('صحيفة دعوى', w / 2, h * 0.12);
    g.font = `${w / 24}px sans-serif`; g.textAlign = 'right';
    ['مقدمة من السيد / أحمد محمد علي', 'ضد السيد / محمود حسن إبراهيم', 'أمام محكمة القاهرة الابتدائية'].forEach((t, i) => g.fillText(t, w * 0.9, h * (0.22 + i * 0.06)));
    g.strokeStyle = '#ddd'; for (let y = h * 0.42; y < h * 0.88; y += h * 0.045) { g.beginPath(); g.moveTo(w * .1, y); g.lineTo(w * .9, y); g.stroke(); }
    g.textAlign = 'center'; g.fillStyle = '#444'; g.fillText('صفحة ' + n, w / 2, h * 0.95);
    return c.toDataURL('image/jpeg', .85);
  };
  const push = () => setTimeout(() => setState(JSON.parse(JSON.stringify(st))), 0);
  const addPage = () => {
    const p = { id: nextId++, rotation: 0, n: st.pages.length + 1 };
    p.thumb = draw(180, 240, p.n, 0);
    st.pages.push(p);
    push();
    onHostMessage({ type: 'pageArrived', count: 1 });
  };
  async function call(cmd, a) {
    await sleep(120);
    switch (cmd) {
      case 'getState': push(); return;
      case 'startClient': {
        const known = st.recent.find(r => r.name === a.name);
        if (known && !a.force) return { exists: true, docs: known.docs };
        st.client = { name: a.name, folder: st.settings.archive + '\\' + a.name, docs: known ? [{ number: 1, type: 'توكيل', case: '', pages: 2 }] : [], totalPages: known ? 2 : 0, cases: known ? ['77 لسنة 2024'] : [] };
        const pending = st.waitingInbox; st.waitingInbox = 0;
        push(); return { name: a.name, pending };
      }
      case 'adoptPending': if (a.accept) { addPage(); } return;
      case 'saveDocument': {
        const d = { number: st.client.docs.length + 1, type: a.type, case: a.case, pages: st.pages.length };
        st.client.docs.push(d); st.client.totalPages += d.pages; if (a.case && !st.client.cases.includes(a.case)) st.client.cases.push(a.case);
        st.pages = []; push();
        return { pages: d.pages, file: `${String(d.number).padStart(2, '0')} - ${a.type}.pdf`, sizeMB: 1 };
      }
      case 'discardDocument': st.pages = []; push(); return;
      case 'finishClient': { const c = st.client; st.recent.unshift({ name: c.name, docs: c.docs.length, modified: '2026-12-10' }); st.client = null; st.pages = []; push(); return { name: c.name, docs: c.docs.length, pages: c.totalPages, folder: c.folder }; }
      case 'rotatePage': { const p = st.pages.find(x => x.id === a.id); p.rotation = (p.rotation + 90) % 360; p.thumb = draw(180, 240, p.n, p.rotation); push(); return; }
      case 'removePage': st.pages = st.pages.filter(x => x.id !== a.id); push(); return;
      case 'movePage': { const i = st.pages.findIndex(x => x.id === a.id), j = i + a.delta; if (j >= 0 && j < st.pages.length) { [st.pages[i], st.pages[j]] = [st.pages[j], st.pages[i]]; push(); } return; }
      case 'preview': { const p = st.pages.find(x => x.id === a.id); return big[p.id + ':' + p.rotation] || (big[p.id + ':' + p.rotation] = draw(900, 1200, p.n, p.rotation)); }
      case 'scan': throw new Error('لم يجد Windows سكانر متصلًا (هذه نسخة تجريبية في المتصفح).');
      case 'addFiles': addPage(); addPage(); return;
      case 'saveSettings': Object.assign(st.settings, a); push(); return;
      case 'browseFolder': return a.current;
      case 'setupMode': if (a.on) setTimeout(() => onHostMessage({ type: 'setupImage' }), 2500); return;
      case 'setupDone': st.settings.setupDone = true; return;
      default: return;
    }
  }
  setTimeout(() => {
    const bar = document.createElement('div');
    bar.className = 'mock-bar';
    bar.innerHTML = '<button class="btn btn-light">+ ورقة من السكانر (محاكاة)</button><button class="btn btn-light">+ صورة في الوارد</button>';
    bar.children[0].onclick = () => { if (st.client) addPage(); else { st.waitingInbox++; push(); } };
    bar.children[1].onclick = () => { st.waitingInbox++; push(); };
    document.body.appendChild(bar);
  }, 0);
  return { call, addPage };
})();

call('getState').catch(e => showError(e));
