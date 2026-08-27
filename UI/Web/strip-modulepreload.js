/**
 * Remove <link rel="modulepreload"> hints from the built index.html. The hinted
 * chunks are needed for interactivity but not for first paint, and on HTTP/1.1
 * they occupy every connection while render-critical resources queue behind them.
 * The module graph still loads (discovered from the entry script) - just without
 * competing with the first paint.
 *
 * Usage: node strip-modulepreload.js [indexHtmlPath]
 */
const fs = require('fs');
const path = require('path');

const indexPath = process.argv[2] || path.join(__dirname, 'dist', 'browser', 'index.html');
const html = fs.readFileSync(indexPath, 'utf8');
const stripped = html.replace(/<link rel="modulepreload" href="[^"]*">/g, '');
fs.writeFileSync(indexPath, stripped);
console.log(`Removed ${(html.length - stripped.length)} bytes of modulepreload hints from ${indexPath}`);
