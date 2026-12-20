let token = 0;

export function countTo(element, from, to, ms) {
    if (!element) return;

    token++;
    const mine = token;
    const reduce = window.matchMedia('(prefers-reduced-motion: reduce)').matches;

    if (reduce || ms <= 0 || from === to) {
        element.textContent = format(to);
        return;
    }

    element.textContent = format(from);

    const started = performance.now();
    const step = (now) => {
        if (mine !== token) return;
        const t = Math.min(1, (now - started) / ms);
        element.textContent = format(Math.round(from + (to - from) * t));
        if (t < 1) requestAnimationFrame(step);
    };
    requestAnimationFrame(step);

    setTimeout(() => {
        if (mine === token) element.textContent = format(to);
    }, ms + 60);
}

function format(value) {
    return value.toLocaleString();
}

export function followLevel(input, readout) {
    if (!input || !readout || input.dataset.followed) return;
    input.dataset.followed = '1';

    input.addEventListener('input', () => {
        const text = Array.from(readout.childNodes).find((node) => node.nodeType === Node.TEXT_NODE);
        if (text) text.nodeValue = input.value;
        else readout.textContent = input.value;
    });
}
