// Router de teclas globales: Ctrl+K (palette) + teclas función (páginas)
window.arkonKeys = {
    _page: null,
    _palette: null,
    _bound: false,

    registerPage: function (dotnetRef) {
        this._page = dotnetRef;
        this._ensure();
    },

    unregisterPage: function () {
        this._page = null;
    },

    registerPalette: function (dotnetRef) {
        this._palette = dotnetRef;
        this._ensure();
    },

    focusElement: function (id) {
        var el = document.getElementById(id);
        if (el) {
            el.focus();
            if (el.select) el.select();
        }
    },

    openPalette: function () {
        if (this._palette) this._palette.invokeMethodAsync('Toggle');
    },

    // Foco al primer campo editable dentro de un contenedor (modales de formulario)
    focusFirstIn: function (containerId) {
        var root = document.getElementById(containerId);
        if (!root) return;
        var fields = root.querySelectorAll('input:not([type="hidden"]):not([readonly]):not([disabled]), select:not([disabled]), textarea:not([disabled])');
        if (fields.length) { fields[0].focus(); if (fields[0].select) fields[0].select(); return; }
        var btns = root.querySelectorAll('button:not([disabled])');
        if (btns.length) btns[0].focus();
    },

    _ensure: function () {
        if (this._bound) return;
        this._bound = true;
        var self = this;
        document.addEventListener('keydown', function (e) {
            // Ctrl+K / Cmd+K: abrir/cerrar palette (siempre, aunque se esté escribiendo)
            if ((e.ctrlKey || e.metaKey) && (e.key === 'k' || e.key === 'K')) {
                e.preventDefault();
                if (self._palette) self._palette.invokeMethodAsync('Toggle');
                return;
            }

            // Teclas de función → página activa (POS, etc.)
            if (e.key === 'F1' || e.key === 'F3' || e.key === 'F4' || e.key === 'F9') {
                if (self._page) {
                    e.preventDefault();
                    self._page.invokeMethodAsync('OnFunctionKey', e.key);
                }
                return;
            }

            // Escape → palette (si abierta) y página (cierra modal superior si hay)
            if (e.key === 'Escape') {
                if (self._palette) self._palette.invokeMethodAsync('OnEscape');
                if (self._page) self._page.invokeMethodAsync('OnEscape');
            }
        });
    }
};
