const fs = require('fs');
const path = 'C:\\proyectos\\Arkon\\Arkon-ONE\\Components\\Pages\\Compras.razor';
let c = fs.readFileSync(path, 'utf8');
const r = [
  ['â€"','—'],
  ['â€¹','‹'],
  ['â€º','›'],
];
r.forEach(([a,b]) => { c = c.split(a).join(b); });
fs.writeFileSync(path, c, 'utf8');
console.log('Done');
