(() => {
  const fades = CSS.supports('animation-timeline: scroll()'), px = n => `${Math.max(0, Math.min(28, n))}px`;
  const edge = rail => { if (fades) return; rail.style.setProperty('--fade-l', px(rail.scrollLeft)); rail.style.setProperty('--fade-r', px(rail.scrollWidth - rail.clientWidth - rail.scrollLeft)); };
  document.addEventListener('scroll', e => { if (e.target.matches?.('.piu-rail')) edge(e.target); }, { capture: true, passive: true });
  PIU.arrives('.piu-rail', rail => {
    const on = rail.querySelector('[aria-current], [aria-pressed=true]');
    if (on) rail.scrollLeft += on.getBoundingClientRect().left - rail.getBoundingClientRect().left - (rail.clientWidth - on.offsetWidth) / 2;
    edge(rail);
  });
})();
