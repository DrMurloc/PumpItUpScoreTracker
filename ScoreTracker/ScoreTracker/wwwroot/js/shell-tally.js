window.searchTally = (() => {
    const WORDS_OF_A_QUESTION = 4;
    const QUESTION_MARK = /[?？]$/;

    const isQuestion = text => QUESTION_MARK.test(text) || text.split(/\s+/).length >= WORDS_OF_A_QUESTION;

    function on(isPhone) {
        let stands = null;
        let beforeErasing = null;
        let counted = '';

        function drop() {
            counted = stands?.text ?? counted;
            stands = beforeErasing = null;
        }

        function send(search, how) {
            if (!search) return;
            drop();
            navigator.sendBeacon?.('/Search/Ended', new URLSearchParams({
                how, asked: isQuestion(search.text) ? 'question' : 'short', screen: isPhone() ? 'phone' : 'desktop'
            }));
        }

        const leaveAt = search => send(search, search?.hasAnswers ? 'answers' : 'nothing');

        function see(text, hasAnswers) {
            if (!text) {
                leaveAt(beforeErasing);
                counted = '';
                return;
            }
            if (!stands && text === counted) return;
            stands = { text, hasAnswers };
            const isErasing = beforeErasing?.text.startsWith(text) && beforeErasing.text !== text;
            if (!isErasing) beforeErasing = stands;
        }

        const take = () => send(stands, 'taken');
        const leave = () => leaveAt(stands);
        window.addEventListener('pagehide', leave);

        return { see, take, leave, drop };
    }

    return { on };
})();
