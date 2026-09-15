window.arkonPrint = {
    // MAUI Blazor Hybrid: usar siempre impresión en sitio para evitar páginas en blanco.
    printElementById: function (elementId, titulo) {
        return window.arkonPrint.printInPlace(elementId);
    },

    // Ticket térmico: page-size al ancho real del papel (80mm/58mm), margen 3mm.
    printTicket: function (elementId, anchoMm) {
        var el = document.getElementById(elementId);
        if (!el) return false;

        var ancho = (anchoMm && anchoMm > 0) ? anchoMm : 80;

        var existingRoot = document.getElementById('arkon-print-root');
        if (existingRoot && existingRoot.parentNode) {
            existingRoot.parentNode.removeChild(existingRoot);
        }

        var printRoot = document.createElement('div');
        printRoot.id = 'arkon-print-root';
        printRoot.style.display = 'none';
        var clone = el.cloneNode(true);
        printRoot.appendChild(clone);
        document.body.appendChild(printRoot);

        var printStyle = document.getElementById('arkon-print-style');
        if (!printStyle) {
            printStyle = document.createElement('style');
            printStyle.id = 'arkon-print-style';
        }

        printStyle.textContent =
            '@media print {' +
            '  body > * { display: none !important; }' +
            '  #arkon-print-root { display: block !important; position: absolute !important; left: 0 !important; top: 0 !important; }' +
            '  #arkon-print-root > * { display: block !important; position: static !important; margin: 0 !important; background: #fff !important; }' +
            '  @page { size: ' + ancho + 'mm auto; margin: 3mm; }' +
            '}';

        document.head.appendChild(printStyle);

        var cleanup = function () {
            try {
                if (printStyle && printStyle.parentNode) {
                    printStyle.parentNode.removeChild(printStyle);
                }
            } catch (e) { /* noop */ }
            try {
                var root = document.getElementById('arkon-print-root');
                if (root && root.parentNode) {
                    root.parentNode.removeChild(root);
                }
            } catch (e2) { /* noop */ }
            window.removeEventListener('afterprint', cleanup);
        };

        window.addEventListener('afterprint', cleanup);
        setTimeout(cleanup, 3000);
        window.print();
        return true;
    },

    // Fallback robusto: clona el contenido en un root temporal y lo imprime.
    printInPlace: function (elementId) {
        var el = document.getElementById(elementId);
        if (!el) return false;

        var existingRoot = document.getElementById('arkon-print-root');
        if (existingRoot && existingRoot.parentNode) {
            existingRoot.parentNode.removeChild(existingRoot);
        }

        var printRoot = document.createElement('div');
        printRoot.id = 'arkon-print-root';
        printRoot.style.display = 'none';
        var clone = el.cloneNode(true);
        printRoot.appendChild(clone);
        document.body.appendChild(printRoot);

        var printStyle = document.getElementById('arkon-print-style');
        if (!printStyle) {
            printStyle = document.createElement('style');
            printStyle.id = 'arkon-print-style';
        }

        printStyle.textContent =
            '@media print {' +
            '  body > * { display: none !important; }' +
            '  #arkon-print-root { display: block !important; position: absolute !important; left: 0 !important; top: 0 !important; width: 100% !important; }' +
            '  #arkon-print-root, #arkon-print-root * { visibility: visible !important; }' +
            '  #arkon-print-root > * { position: static !important; width: 100% !important; margin: 0 !important; background: #fff !important; }' +
            '  .print-modal-hdr { display: none !important; }' +
            '  .print-overlay, .print-modal { display: none !important; }' +
            '  @page { margin: 12mm; }' +
            '}';

        document.head.appendChild(printStyle);

        var cleanup = function () {
            try {
                if (printStyle && printStyle.parentNode) {
                    printStyle.parentNode.removeChild(printStyle);
                }
            } catch (e) { /* noop */ }
            try {
                var root = document.getElementById('arkon-print-root');
                if (root && root.parentNode) {
                    root.parentNode.removeChild(root);
                }
            } catch (e2) { /* noop */ }
            window.removeEventListener('afterprint', cleanup);
        };

        window.addEventListener('afterprint', cleanup);
        setTimeout(cleanup, 3000);
        window.print();
        return true;
    }
};

window.focusElement = function (el) {
    if (el) el.focus();
};
