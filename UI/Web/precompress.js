/**
 * Precompress build output with maximum-quality Brotli and Gzip so the server
 * can serve static `.br`/`.gz` siblings instead of compressing at runtime
 * (runtime compression uses a fast/low ratio to keep CPU cost down).
 *
 * Usage: node precompress.js [dir]   (default: dist/browser)
 */
const fs = require('fs');
const path = require('path');
const zlib = require('zlib');

const root = process.argv[2] || path.join(__dirname, 'dist', 'browser');
const extensions = new Set([
  '.js', '.css', '.html', '.json', '.svg', '.txt', '.xml',
  '.webmanifest', '.ttf', '.otf', '.eot', '.ftl', '.wasm', '.mjs'
]);
const MIN_SIZE = 1024; // compressing tiny files is all overhead

let count = 0;
let savedBytes = 0;

function walk(dir) {
  for (const entry of fs.readdirSync(dir, { withFileTypes: true })) {
    const full = path.join(dir, entry.name);
    if (entry.isDirectory()) {
      walk(full);
      continue;
    }
    const ext = path.extname(entry.name).toLowerCase();
    if (!extensions.has(ext)) continue;
    const source = fs.readFileSync(full);
    if (source.length < MIN_SIZE) continue;

    const br = zlib.brotliCompressSync(source, {
      params: {
        [zlib.constants.BROTLI_PARAM_QUALITY]: zlib.constants.BROTLI_MAX_QUALITY,
        [zlib.constants.BROTLI_PARAM_SIZE_HINT]: source.length,
      },
    });
    if (br.length < source.length) fs.writeFileSync(full + '.br', br);

    const gz = zlib.gzipSync(source, { level: zlib.constants.Z_BEST_COMPRESSION });
    if (gz.length < source.length) fs.writeFileSync(full + '.gz', gz);

    count++;
    savedBytes += source.length - Math.min(br.length, gz.length, source.length);
  }
}

walk(root);
console.log(`Precompressed ${count} files under ${root} (saved ~${Math.round(savedBytes / 1024)}KB vs raw)`);
