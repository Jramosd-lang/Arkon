window.arkonPrint = {
    // Imprime un nodo HTML específico por id, dentro de una ventana aislada
    printElementById: function (elementId, titulo) {
        var el = document.getElementById(elementId);
        if (!el) return false;
        var printWin = window.open('', '_blank', 'width=900,height=700');
        if (!printWin) {
            // Fallback: inyectar estilos de impresión que ocultan todo excepto el target
            var printStyle = document.createElement('style');
            printStyle.id = 'arkon-print-style';
            printStyle.textContent =
                '@media print {' +
                '  body > * { display: none !important; }' +
                '  .print-overlay { display: block !important; position: static !important; background: none !important; padding: 0 !important; }' +
                '  .print-modal  { box-shadow: none !important; margin: 0 !important; }' +
                '  .print-modal-hdr { display: none !important; }' +
                '  .print-content { display: block !important; }' +
                '}';
            document.head.appendChild(printStyle);
            window.print();
            document.head.removeChild(printStyle);
            return true;
        }
        var styles = '';
        var sheets = document.styleSheets;
        for (var i = 0; i < sheets.length; i++) {
            try {
                var rules = sheets[i].cssRules;
                if (!rules) continue;
                for (var j = 0; j < rules.length; j++) {
                    styles += rules[j].cssText + '\n';
                }
            } catch (e) { /* cross-origin */ }
        }
        printWin.document.open();
        printWin.document.write('<!DOCTYPE html><html><head><title>' + (titulo || 'Documento') + '</title><style>' + styles + ' body{font-family:Inter,system-ui,sans-serif; margin:0; padding:24px; background:#fff;} @page{margin:12mm}</style></head><body>' + el.innerHTML + '</body></html>');
        printWin.document.close();
        setTimeout(function () {
            printWin.focus();
            printWin.print();
        }, 250);
        return true;
    }
};

window.focusElement = function (el) {
    if (el) el.focus();
};
