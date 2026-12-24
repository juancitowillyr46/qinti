// Builds the demo pages from their templates, embedding the Nunito font as base64
// so each page stays self-contained (works offline and from file://).
//   index.template.html  -> demo/chat/index.html   (scenarios, video and phone views)
//   actors.template.html -> demo/chat/actors.html  (three chats side by side)
// Usage, from the repo root: node demo/chat/src/build.js
const fs = require("fs");
const path = require("path");

const src = __dirname;
const font = fs.readFileSync(path.join(src, "nunito-latin.woff2")).toString("base64");

[["index.template.html", "index.html"], ["actors.template.html", "actors.html"]].forEach(([tpl, page]) => {
  const out = path.join(src, "..", page);
  const html = fs.readFileSync(path.join(src, tpl), "utf8").replace("__NUNITO_WOFF2_BASE64__", font);
  fs.writeFileSync(out, html);
  console.log("built", out, html.length, "bytes");
});
