(() => {
  const OURS = 'img:has(+ [data-instead]), .piu-chart > .cover > .art, .piu-tile > .art, .piu-face > img, .piu-monogram > img, .piu-player > .flag, .piu-openboard > .light, .piu-picks .pick > img', lose = picture => { picture.dataset.lost = ''; };
  document.addEventListener('error', e => { if (e.target.matches?.(OURS)) lose(e.target); }, true);
  document.addEventListener('load', e => { if (e.target.matches?.('img[data-lost]')) delete e.target.dataset.lost; }, true);
  PIU.arrives(OURS, picture => { if (picture.complete && !picture.naturalWidth) picture.decode().catch(() => lose(picture)); });
})();
