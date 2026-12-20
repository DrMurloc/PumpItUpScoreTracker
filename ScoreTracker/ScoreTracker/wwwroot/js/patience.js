const PATTERNS = ['patience-mrun', 'patience-spin', 'patience-run', 'patience-cross'];

export function shuffleEachCycle(pad) {
    if (!pad) return;

    const clock = pad.querySelector('.patience-dl');
    if (!clock) return;

    clock.addEventListener('animationiteration', () => {
        const next = PATTERNS[Math.floor(Math.random() * PATTERNS.length)];
        for (const pattern of PATTERNS) {
            if (pattern !== next) pad.classList.remove(pattern);
        }
        pad.classList.add(next);
    });
}
