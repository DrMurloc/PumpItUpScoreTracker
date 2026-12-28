(() => {
  const tellCut = e => {
    const chart = e.target.closest?.('.piu-chartname, .piu-chart .name, .piu-chartrow .name'), name = chart?.matches('.name') ? chart : chart?.querySelector('.name'); if (!name) return;
    if (name.scrollWidth > name.clientWidth + 1 || name.closest('.piu-drawn') && name.scrollHeight > name.clientHeight + 1) chart.dataset.tip = name.firstChild.data.trim().replace(/\S{30}/g, '$&\u200b'); else delete chart.dataset.tip;
  };
  document.addEventListener('pointerover', tellCut, true); document.addEventListener('focusin', tellCut, true);
})();
