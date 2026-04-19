// Arkon-ONE — Theme manager
// Apply saved theme immediately (called inline in <head> to prevent FOUC)
(function () {
    var t = localStorage.getItem('arkon-theme') || 'light';
    document.documentElement.setAttribute('data-theme', t);
})();

function getArkonTheme() {
    return localStorage.getItem('arkon-theme') || 'light';
}

function setArkonTheme(theme) {
    localStorage.setItem('arkon-theme', theme);
    document.documentElement.setAttribute('data-theme', theme);
}

function toggleArkonTheme() {
    var next = getArkonTheme() === 'dark' ? 'light' : 'dark';
    setArkonTheme(next);
    return next;
}
