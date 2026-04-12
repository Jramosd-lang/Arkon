window.arkonPrint = {
    // Imprime un nodo HTML específico por id, dentro de una ventana aislada
    printElementById: function (elementId, titulo) {
        var el = document.getElementById(elementId);
        if (!el) return false;
        var printWin = window.open('', '_blank', 'width=900,height=700');
        if (!printWin) {
            // Fallback: agregar clase al body y usar window.print()
            document.body.classList.add('arkon-printing');
            el.classList.add('arkon-print-target');
            window.print();
            document.body.classList.remove('arkon-printing');
            el.classList.remove('arkon-print-target');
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
