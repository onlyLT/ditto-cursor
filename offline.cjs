// Rebuild the portable copy with fonts, styles, icons and scripts embedded.
const fs = require('node:fs');
const path = require('node:path');
const source = file => path.join(__dirname, 'dist', file);
const read = file => fs.readFileSync(source(file), 'utf8');
const embed = (file, mime) => 'data:' + mime + ';base64,' + fs.readFileSync(source(file)).toString('base64');
const css = read('style.css').replace(/url\((fonts\/[^)]+\.woff2)\)/g, (_, font) =>
  'url(' + embed(font, 'font/woff2') + ')');
const scripts = [];
const result = read('index.html')
  .replace('href="icon.svg"', 'href="' + embed('icon.svg', 'image/svg+xml') + '"')
  .replace('<link rel="stylesheet" href="style.css">', () => '<style>\n' + css + '\n</style>')
  .replace(/<script defer src="([^"]+)"><\/script>/g, (_, src) => {
    scripts.push('<script>\n' + read(src) + '\n</script>');
    return '';
  })
  .replace('</body>', () => scripts.join('\n') + '\n<!--\n' + read('fonts/LICENSE.txt') + '\n-->\n</body>');
const output = path.resolve(__dirname, '..', '百变怪游乐场.html');
fs.writeFileSync(output, result);
console.log(output, fs.statSync(output).size);
