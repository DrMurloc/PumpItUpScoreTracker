(() => {
  const NEXT = 'piu-next', FRESH = 30000, PAGER = '.piu-pager', LISTS = 'ol, ul, table, [role=list]', ANSWERS = ['pointerdown', 'keydown', 'wheel', 'touchmove'];
  const carry = way => { try { if (way) sessionStorage.setItem(NEXT, JSON.stringify({ ...way, at: Date.now() })); else sessionStorage.removeItem(NEXT); } catch { } };
  const carried = (() => { try { const way = JSON.parse(sessionStorage.getItem(NEXT)); sessionStorage.removeItem(NEXT); return way && Date.now() - way.at < FRESH ? way : null; } catch { return null; } })();

  let stop = () => { };
  const goTo = (find, reached) => {
    stop(); let at = null; const look = () => { if (at?.isConnected) return; const el = find(); if (!el) return; at = el; reached(el); };
    const seen = new MutationObserver(look), over = setTimeout(() => stop(), FRESH), letGo = () => { stop(); if (at) carry(null); };
    stop = () => { seen.disconnect(); clearTimeout(over); ANSWERS.forEach(type => document.removeEventListener(type, letGo, true)); stop = () => { }; };
    seen.observe(document, { subtree: true, childList: true, characterData: true, attributes: true, attributeFilter: ['data-mark', 'data-at', 'data-found', 'class'] });
    ANSWERS.forEach(type => document.addEventListener(type, letGo, { capture: true, passive: true })); look();
  };
  const isPlain = e => e.button === 0 && !e.ctrlKey && !e.metaKey && !e.shiftKey && !e.altKey;
  const A_FRAME = 300, NO_FRAMES = 60; let followed = null, isLeaving = false;
  const follow = link => {
    let isOver = false; const go = () => { if (isOver) return; isOver = true; followed = link; link.click(); followed = null; isLeaving = true; };
    requestAnimationFrame(() => setTimeout(go)); setTimeout(go, isLeaving ? NO_FRAMES : A_FRAME);
  };
  const isFollowed = link => link === followed, isOnItsWay = () => isLeaving;
  addEventListener('pageshow', () => { isLeaving = false; });
  Object.assign(PIU, { carry, carried, goTo, isPlain, follow, isFollowed, isOnItsWay });

  const listOf = pager => {
    for (let around = pager; around && around !== document.body; around = around.parentElement) for (let el = around.previousElementSibling; el; el = el.previousElementSibling) { const list = el.matches(LISTS) ? el : el.querySelector(LISTS); if (list) return list; }
    return null;
  };
  const toTheTop = list => {
    list.tabIndex = -1; list.focus({ preventScroll: true }); if (list.scrollHeight > list.clientHeight + 1) list.scrollTo({ top: 0, behavior: 'instant' });
    const { top } = list.getBoundingClientRect(); if (top < 0 || top > innerHeight - 160) list.scrollIntoView({ block: 'start', behavior: 'instant' });
  };
  const turn = (pager, was) => goTo(() => { const now = document.querySelectorAll(PAGER)[pager]; return now && now.dataset.at !== was ? listOf(now) : null; }, toTheTop);
  document.addEventListener('click', e => {
    const to = e.target.closest?.(`${PAGER} > :is(a, button)`); if (!to || !isPlain(e) || to.matches(':disabled, [aria-disabled=true], [aria-current]')) return;
    const pager = [...document.querySelectorAll(PAGER)].indexOf(to.parentElement), was = to.parentElement.dataset.at; if (to.matches('a')) carry({ pager, was }); turn(pager, was);
  });
  if (carried?.pager >= 0) turn(carried.pager, carried.was);

  document.addEventListener('click', e => {
    const by = e.target.closest?.('.piu-more > .piu-btn'); if (!by || by.matches(':disabled')) return;
    const list = listOf(by.parentElement), had = list?.children.length;
    goTo(() => list?.children.length > had && !by.isConnected && list.children[had], first => {
      if (document.activeElement !== document.body) return; const to = first.querySelector('a[href], button') ?? first;
      if (to === first) first.tabIndex = -1; to.focus({ preventScroll: true });
    });
  });
})();
