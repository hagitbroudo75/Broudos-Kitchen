// Broudo's Kitchen – site behaviour (vanilla JS, no dependencies). Based on the prototype's design/js/site.js.
(function () {
  const $ = (s, r = document) => r.querySelector(s);
  const $$ = (s, r = document) => Array.from(r.querySelectorAll(s));

  // Pot menu
  const potBtn = $('[data-pot-toggle]');
  const potMenu = $('#pot-menu');
  function setPot(open) {
    potMenu.hidden = !open;
    potBtn.setAttribute('aria-expanded', String(open));
  }
  if (potBtn && potMenu) {
    potBtn.addEventListener('click', () => {
      setPot(potMenu.hidden);
      if (!potMenu.hidden) $('a', potMenu).focus();
    });
    document.addEventListener('click', (e) => {
      if (!potMenu.hidden && !potMenu.contains(e.target) && !potBtn.contains(e.target)) setPot(false);
    });
    document.addEventListener('keydown', (e) => {
      if (e.key === 'Escape' && !potMenu.hidden) { setPot(false); potBtn.focus(); }
    });
  }

  // Favourites (stage A: not saved yet)
  $$('[data-fav]').forEach((b) => b.addEventListener('click', (e) => {
    e.preventDefault();
    b.setAttribute('aria-pressed', String(b.getAttribute('aria-pressed') !== 'true'));
  }));

  // Recipe lists: category filter, free-text search, sort. ?cat= and ?q= preselect them.
  const grid = $('[data-grid]');
  const filters = $('[data-filters]');
  const search = $('[data-search-input]');
  const sort = $('[data-sort]');
  const count = $('[data-count]');
  if (grid) {
    const params = new URLSearchParams(location.search);
    let cat = params.get('cat') || 'הכל';
    if (search && params.get('q')) search.value = params.get('q');
    const items = () => $$('.card', grid).map((c) => c.closest('.status-wrap') || c);
    const originalOrder = items();
    function apply() {
      const words = (search ? search.value : '').replace(/#/g, ' ').replace(/_/g, ' ').trim().toLowerCase().split(/\s+/).filter(Boolean);
      let n = 0;
      items().forEach((item) => {
        const card = item.matches('.card') ? item : $('.card', item);
        const text = (card.dataset.search || '').replace(/_/g, ' ').toLowerCase();
        const show = (cat === 'הכל' || (card.dataset.cat || '').split('|').includes(cat)) && words.every((w) => text.includes(w));
        item.hidden = !show;
        if (show) n++;
      });
      if (count) count.textContent = n === 0 ? 'לא נמצאו מתכונים' : n === 1 ? 'מתכון אחד' : n + ' מתכונים';
    }
    if (filters) {
      const known = $$('[data-cat]', filters).some((x) => x.dataset.cat === cat);
      if (!known) cat = 'הכל';
      $$('[data-cat]', filters).forEach((x) => x.setAttribute('aria-pressed', String(x.dataset.cat === cat)));
      filters.addEventListener('click', (e) => {
        const b = e.target.closest('[data-cat]');
        if (!b) return;
        cat = b.dataset.cat;
        $$('[data-cat]', filters).forEach((x) => x.setAttribute('aria-pressed', String(x === b)));
        apply();
      });
    }
    if (search) search.addEventListener('input', apply);
    if (sort) sort.addEventListener('change', () => {
      const list = sort.value === 'name'
        ? originalOrder.slice().sort((a, b) => ($('.card-title', a).textContent).localeCompare($('.card-title', b).textContent, 'he'))
        : originalOrder;
      list.forEach((el) => grid.appendChild(el));
    });
    apply();
  }

  // Tabs (my recipe book). ?tab= opens a tab.
  const tabs = $('[data-tabs]');
  if (tabs) {
    function openTab(name) {
      $$('[data-tab-target]', tabs).forEach((t) => t.setAttribute('aria-selected', String(t.dataset.tabTarget === name)));
      $$('[data-tab-panel]').forEach((p) => { p.hidden = p.dataset.tabPanel !== name; });
    }
    tabs.addEventListener('click', (e) => {
      const t = e.target.closest('[data-tab-target]');
      if (t) openTab(t.dataset.tabTarget);
    });
    const wanted = new URLSearchParams(location.search).get('tab');
    if (wanted && $(`[data-tab-target="${wanted}"]`, tabs)) openTab(wanted);
  }

  // Recipe gallery: a thumbnail shows its photo large
  const thumbs = $('[data-thumbs]');
  const mainImage = $('[data-main-image]');
  if (thumbs && mainImage) thumbs.addEventListener('click', (e) => {
    const b = e.target.closest('[data-large]');
    if (!b) return;
    mainImage.src = b.dataset.large;
    $$('[data-large]', thumbs).forEach((x) => x.setAttribute('aria-pressed', String(x === b)));
  });

  // Quantity scaling – changes the display only, never the stored recipe.
  // Non-numeric amounts ("לפי הטעם") are not scaled; times, temperatures and pan sizes are never scaled.
  function fmt(n) {
    const w = Math.floor(n), f = n - w;
    if (Math.abs(f) < 0.01) return String(w);
    if (Math.abs(f - 0.5) < 0.01) return w ? w + '½' : '½';
    if (Math.abs(f - 0.25) < 0.01) return w ? w + '¼' : '¼';
    if (Math.abs(f - 0.75) < 0.01) return w ? w + '¾' : '¾';
    return String(Math.round(n * 10) / 10);
  }
  let factor = 1;
  function scaleName() {
    if (factor === 1) return 'כמות מקורית';
    if (factor === 0.5) return 'חצי כמות';
    if (factor === 2) return 'כמות כפולה';
    return 'פי ' + fmt(factor);
  }
  function renderIngs() {
    $$('.ing').forEach((li) => {
      const q = parseFloat(li.dataset.qty);
      const out = isNaN(q) ? li.dataset.qty : fmt(q * factor);
      $('strong', li).textContent = (out + ' ' + (li.dataset.unit || '')).trim();
    });
    const y = $('[data-yield]');
    if (y) {
      const q = parseFloat(y.dataset.yieldQty);
      const base = (isNaN(q) ? '' : fmt(q) + ' ') + y.dataset.yieldUnit;
      y.textContent = factor === 1 ? base : base + ' · ×' + fmt(factor);
    }
    const note = $('[data-scale-note]'); if (note) note.hidden = factor === 1;
    const cs = $('[data-cook-scale]'); if (cs) cs.textContent = 'מצב בישול · ' + scaleName();
  }
  const scale = $('[data-scale]');
  const custom = $('#custom-factor');
  const factorInput = $('[data-factor-input]');
  function readCustom() {
    const v = parseFloat(String(factorInput.value).replace(',', '.'));
    return v > 0 && v <= 20 ? v : 1;
  }
  if (scale) {
    scale.addEventListener('click', (e) => {
      const b = e.target.closest('[data-factor]');
      if (!b) return;
      const isCustom = b.dataset.factor === 'custom';
      $$('[data-factor]', scale).forEach((x) => x.setAttribute('aria-pressed', String(x === b)));
      if (custom) {
        custom.hidden = !isCustom;
        $('[data-factor="custom"]', scale).setAttribute('aria-expanded', String(isCustom));
      }
      factor = isCustom ? readCustom() : parseFloat(b.dataset.factor);
      if (isCustom) factorInput.focus();
      renderIngs();
      renderCook();
    });
    if (factorInput) factorInput.addEventListener('input', () => { factor = readCustom(); renderIngs(); renderCook(); });
    renderIngs();
  }

  // Cooking mode
  const cook = $('[data-cook]');
  let tab = 'ing';
  const done = {};
  let wakeLock = null;
  let opener = null;
  function renderCook() {
    if (!cook) return;
    const list = $('[data-cook-list]', cook);
    const items = tab === 'ing'
      ? $$('.ing').map((li) => ($('strong', li).textContent + ' · ' + li.dataset.name).replace(/^ · /, ''))
      : $$('[data-steps] li').map((li, i) => (i + 1) + '. ' + li.textContent);
    list.innerHTML = '';
    items.forEach((t, i) => {
      const key = tab + i;
      const b = document.createElement('button');
      b.className = 'cook-item';
      b.setAttribute('aria-pressed', String(!!done[key]));
      b.innerHTML = '<span class="box" aria-hidden="true"></span>';
      const span = document.createElement('span'); span.style.flex = '1'; span.textContent = t;
      b.appendChild(span);
      b.addEventListener('click', () => { done[key] = !done[key]; b.setAttribute('aria-pressed', String(done[key])); });
      list.appendChild(b);
    });
    $$('[data-tab]', cook).forEach((x) => x.setAttribute('aria-selected', String(x.dataset.tab === tab)));
  }
  async function requestWakeLock() {
    try { if ('wakeLock' in navigator) wakeLock = await navigator.wakeLock.request('screen'); } catch (_) { /* not supported: no promise made */ }
  }
  function closeCook() {
    cook.hidden = true;
    document.body.style.overflow = '';
    if (wakeLock) { wakeLock.release(); wakeLock = null; }
    if (opener) opener.focus();
  }
  if (cook) {
    $('[data-cook-open]').addEventListener('click', (e) => {
      opener = e.currentTarget;
      cook.hidden = false; document.body.style.overflow = 'hidden'; renderCook();
      $('[data-cook-close]', cook).focus();
      requestWakeLock();
    });
    // The screen lock is released when the tab is hidden; take it again on return
    document.addEventListener('visibilitychange', () => { if (!cook.hidden && document.visibilityState === 'visible') requestWakeLock(); });
    $('[data-cook-close]').addEventListener('click', closeCook);
    document.addEventListener('keydown', (e) => { if (e.key === 'Escape' && !cook.hidden) closeCook(); });
    $('[data-cook-reset]').addEventListener('click', () => { Object.keys(done).forEach((k) => delete done[k]); renderCook(); });
    $$('[data-tab]', cook).forEach((x) => x.addEventListener('click', () => { tab = x.dataset.tab; renderCook(); }));
  }

  // Print and share
  const print = $('[data-print]');
  if (print) print.addEventListener('click', () => window.print());
  const share = $('[data-share]');
  if (share) share.addEventListener('click', async () => {
    const data = { title: document.title, url: location.href };
    if (navigator.share) { try { await navigator.share(data); } catch (_) {} }
    else if (navigator.clipboard) { await navigator.clipboard.writeText(location.href); $('span', share).textContent = 'הקישור הועתק'; }
  });
})();
