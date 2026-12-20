const DASH = ' – ';
const TRAVEL = '(100% - var(--range-thumb))';
const HALF = 'var(--range-thumb) / 2';

export function attach(root) {
    if (!root || root.dataset.rangeAttached) return;

    const inputs = root.querySelectorAll('input[type=range]');
    const fill = root.querySelector('[data-range-fill]');
    const readout = root.querySelector('[data-range-readout]');
    if (inputs.length !== 2 || !fill || !readout) return;

    root.dataset.rangeAttached = '1';

    let resting = null;
    let committed = true;
    let labels = null;
    let labelsRaw = null;

    root.addEventListener('input', () => {
        if (resting === null) resting = readout.textContent;
        committed = false;
        paint();
    });

    root.addEventListener('change', () => {
        committed = true;
        resting = null;
    });

    root.addEventListener('pointerup', settle);
    root.addEventListener('pointercancel', settle);
    root.addEventListener('touchend', settle);

    function settle() {
        setTimeout(() => {
            if (!committed && resting !== null) readout.textContent = resting;
            resting = null;
        }, 0);
    }

    function paint() {
        const min = Number(root.dataset.rangeMin);
        const max = Number(root.dataset.rangeMax);
        const span = max - min;

        const a = Number(inputs[0].value);
        const b = Number(inputs[1].value);
        const low = Math.min(a, b);
        const high = Math.max(a, b);

        const along = (value) => (span > 0 ? (value - min) / span : 0);
        fill.style.left = `calc(${HALF} + ${along(low)} * ${TRAVEL})`;
        fill.style.right = `calc(100% - ${HALF} - ${along(high)} * ${TRAVEL})`;

        readout.textContent = label(low, min) + DASH + label(high, min);
    }

    function label(value, min) {
        const raw = root.dataset.rangeLabels;
        if (raw) {
            if (raw !== labelsRaw) {
                labelsRaw = raw;
                labels = JSON.parse(raw);
            }

            const step = Math.max(1, Number(root.dataset.rangeStep) || 1);
            const word = labels[Math.round((value - min) / step)];
            if (word !== undefined) return word;
        }

        return (root.dataset.rangePrefix || '') + value;
    }
}
