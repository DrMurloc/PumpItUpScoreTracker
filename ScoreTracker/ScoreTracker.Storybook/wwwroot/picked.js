(() => {
  const root = document.documentElement, CASES = ['long', 'double', 'grey', 'noart', 'offline', 'calm'], key = what => `piu-storybook-${what}`;
  const read = (what, none) => { try { return localStorage.getItem(key(what)) ?? none; } catch { return none; } };
  const keep = (what, value) => { try { localStorage.setItem(key(what), value); } catch { } };
  const picked = { mix: read('mix', root.dataset.mix), view: read('view', 'full'), hard: new Set(read('hard', '').split(' ').filter(Boolean)) };
  const show = () => { root.dataset.mix = picked.mix; root.dataset.view = picked.view; for (const name of CASES) root.toggleAttribute(`data-${name}`, picked.hard.has(name)); };
  const pick = (what, value) => { picked[what] = value; keep(what, what === 'hard' ? [...value].join(' ') : value); show(); };
  window.Storybook = { picked, pick }; show();
})();
