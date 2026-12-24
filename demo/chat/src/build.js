// Builds demo/chat/index.html from index.template.html, embedding the Nunito font
// as base64 so the page stays self-contained (works offline and from file://).
// Usage, from the repo root: node demo/chat/src/build.js
const fs = require("fs");
const path = require("path");

const src = __dirname;
const out = path.join(src, "..", "index.html");
const font = fs.readFileSync(path.join(src, "nunito-latin.woff2")).toString("base64");
const html = fs.readFileSync(path.join(src, "index.template.html"), "utf8")
  .replace("__NUNITO_WOFF2_BASE64__", font);

fs.writeFileSync(out, html);
console.log("built", out, html.length, "bytes");
