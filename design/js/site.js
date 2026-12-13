// Broudo's Kitchen – prototype behaviour (vanilla JS, no dependencies)
(function () {
  const $ = (s, r = document) => r.querySelector(s);
  const $$ = (s, r = document) => Array.from(r.querySelectorAll(s));

  // Pot menu
  const potBtn = $('[data-pot-toggle]');
  const potMenu = $('#pot-menu');
  if (potBtn && potMenu) {
    potBtn.addEventListener('click', () => {
      const open = potMenu.hidden;
      potMenu.hidden = !open;
      potBtn.setAttribute('aria-expanded', String(open));
    });
    document.addEventListener('click', (e) => {
      if (!potMenu.hidden && !potMenu.contains(e.target) && !potBtn.contains(e.target)) {
        potMenu.hidden = true;
        potBtn.setAttribute('aria-expanded', 'false');
      }
    });
  }

  // Favourites (prototype only: not persisted)
  $$('[data-fav]').forEach((b) => b.addEventListener('click', (e) => {
    e.preventDefault();
    b.setAttribute('aria-pressed', String(b.getAttribute('aria-pressed') !== 'true'));
  }));

  // Category filter on the all-recipes page
  const filters = $('[data-filters]');
  const grid = $('[data-grid]');
  const count = $('[data-count]');
  function applyFilter(cat) {
    let n = 0;
    $$('.card', grid).forEach((c) => {
      const show = cat === 'הכל' || c.dataset.cat === cat;
      c.hidden = !show;
      if (show) n++;
    });
    if (count) count.textContent = n ? n + ' מתכונים' : 'אין עדיין מתכונים בקטגוריה הזו';
  }
  if (filters && grid) {
    filters.addEventListener('click', (e) => {
      const b = e.target.closest('[data-cat]');
      if (!b) return;
      $$('[data-cat]', filters).forEach((x) => x.setAttribute('aria-pressed', String(x === b)));
      applyFilter(b.dataset.cat);
    });
    applyFilter('הכל');
  }

  // Quantity scaling – changes the display only, never the stored recipe
  function fmt(n) {
    const w = Math.floor(n), f = n - w;
    if (Math.abs(f) < 0.01) return String(w);
    if (Math.abs(f - 0.5) < 0.01) return w ? w + '½' : '½';
    if (Math.abs(f - 0.25) < 0.01) return w ? w + '¼' : '¼';
    if (Math.abs(f - 0.75) < 0.01) return w ? w + '¾' : '¾';
    return n.toFixed(1);
  }
  const yields = { 0.5: 'חלה גדולה אחת', 1: '2 חלות גדולות', 2: '4 חלות גדולות' };
  const scaleNames = { 0.5: 'חצי כמות', 1: 'כמות מקורית', 2: 'כמות כפולה' };
  let factor = 1;
  function renderIngs() {
    $$('.ing').forEach((li) => {
      const q = parseFloat(li.dataset.qty);
      const out = isNaN(q) ? li.dataset.qty : fmt(q * factor);
      $('strong', li).textContent = (out + ' ' + (li.dataset.unit || '')).trim();
    });
    const y = $('[data-yield]'); if (y) y.textContent = yields[factor];
    const note = $('[data-scale-note]'); if (note) note.hidden = factor === 1;
    const cs = $('[data-cook-scale]'); if (cs) cs.textContent = 'מצב בישול · ' + scaleNames[factor];
  }
  const scale = $('[data-scale]');
  if (scale) {
    scale.addEventListener('click', (e) => {
      const b = e.target.closest('[data-factor]');
      if (!b) return;
      factor = parseFloat(b.dataset.factor);
      $$('[data-factor]', scale).forEach((x) => x.setAttribute('aria-pressed', String(x === b)));
      renderIngs();
      renderCook();
    });
    renderIngs();
  }

  // Cooking mode
  const cook = $('[data-cook]');
  let tab = 'ing';
  const done = {};
  let wakeLock = null;
  function renderCook() {
    if (!cook) return;
    const list = $('[data-cook-list]', cook);
    const items = tab === 'ing'
      ? $$('.ing').map((li) => $('strong', li).textContent + ' · ' + $('span', li).firstChild.textContent)
      : $$('[data-steps] li').map((li, i) => (i + 1) + '. ' + li.textContent);
    list.innerHTML = '';
    items.forEach((t, i) => {
      const key = tab + i;
      const b = document.createElement('button');
      b.className = 'cook-item';
      b.setAttribute('aria-pressed', String(!!done[key]));
      b.innerHTML = '<span class="box"></span>';
      const span = document.createElement('span'); span.style.flex = '1'; span.textContent = t;
      b.appendChild(span);
      b.addEventListener('click', () => { done[key] = !done[key]; b.setAttribute('aria-pressed', String(done[key])); });
      list.appendChild(b);
    });
    $$('[data-tab]', cook).forEach((x) => x.setAttribute('aria-selected', String(x.dataset.tab === tab)));
  }
  if (cook) {
    $('[data-cook-open]').addEventListener('click', async () => {
      cook.hidden = false; renderCook();
      try { if ('wakeLock' in navigator) wakeLock = await navigator.wakeLock.request('screen'); } catch (_) { /* not supported: no promise made */ }
    });
    $('[data-cook-close]').addEventListener('click', () => { cook.hidden = true; if (wakeLock) { wakeLock.release(); wakeLock = null; } });
    $('[data-cook-reset]').addEventListener('click', () => { Object.keys(done).forEach((k) => delete done[k]); renderCook(); });
    $$('[data-tab]', cook).forEach((x) => x.addEventListener('click', () => { tab = x.dataset.tab; renderCook(); }));
  }

  // Share
  const share = $('[data-share]');
  if (share) share.addEventListener('click', async () => {
    const data = { title: document.title, url: location.href };
    if (navigator.share) { try { await navigator.share(data); } catch (_) {} }
    else if (navigator.clipboard) { await navigator.clipboard.writeText(location.href); share.lastChild.textContent = 'הקישור הועתק'; }
  });
})();
