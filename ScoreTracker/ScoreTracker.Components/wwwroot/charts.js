(() => {
  const tellCut = e => {
    const chart = e.target.closest?.('.piu-chartname'), name = chart?.querySelector('.name'); if (!name) return;
    if (name.scrollWidth > name.clientWidth + 1) chart.dataset.tip = name.textContent.trim().replace(/\S{30}/g, '$&\u200b'); else delete chart.dataset.tip;
  };
  document.addEventListener('pointerover', tellCut, true); document.addEventListener('focusin', tellCut, true);
})();
