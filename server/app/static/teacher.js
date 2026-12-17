// EduSafe - учителски изглед (само своя кабинет). Без външни библиотеки.
// © NV Technology LTD & TSN
"use strict";

const T = {
  bg: {
    title: "EduSafe", role: "учител", signin: "Влез", logout: "Изход",
    err_login: "Грешен потребител или парола. Използвайте учителския акаунт, създаден от администратора в конзолата (Училища → зала → Учител), не акаунта за Windows.", err_many: "Твърде много неуспешни опити. Опитайте отново след 15 минути.",
    username: "Потребител", password: "Парола",
    hi_morning: "Добро утро!", hi_day: "Добър ден!", hi_evening: "Добър вечер!",
    login_lead: "Влезте, за да видите компютрите в своя кабинет.", login_btn: "Влез в класа",
    login_note: "Влиза се с учителския акаунт, който администраторът е създал за вас.",
    board_title: "Класната стая", board_line: "на един поглед", board_points: ["Виждате кой компютър е онлайн", "Заключвате екраните с едно натискане", "Пращате съобщение на целия клас"],
    online_n: "%d от %d онлайн", no_devices: "В този кабинет още няма компютри.",
    lock_class: "Заключи класа", msg_class: "Съобщение до класа", unlock_all: "Отключи всички",
    watch: "Гледай екрана", lock: "Заключи", unlock: "Отключи", message: "Съобщение",
    locked: "заключен", offline: "офлайн", alert: "сигнал",
    lock_prompt: "Текст на екрана за заключване (по желание):",
    msg_prompt: "Съобщение до ученика:", msg_class_prompt: "Съобщение до целия клас:",
    confirm_lock_class: "Да заключа ли екраните на целия клас?",
    confirm_unlock_all: "Да отключа ли всички компютри в класа?",
    sent: "Изпратено", sent_n: "Изпратено до %d компютъра", done: "Готово",
    live_waiting: "Изчакване на кадър от компютъра…",
    live_offline: "Компютърът е офлайн – няма да дойде кадър, докато не се свърже.",
    live_hint: "Виждате екрана на живо. Ученикът вижда надпис, че екранът се наблюдава.",
    close: "Затвори", ok: "Добре", cancel: "Отказ", confirm_title: "Потвърждение", no_classroom: "Няма зададен кабинет. Обърнете се към администратора.",
    ago_s: "преди %d сек.", ago_m: "преди %d мин.", ago_h: "преди %d ч.", ago_d: "преди %d дни", never: "никога",
  },
  en: {
    title: "EduSafe", role: "teacher", signin: "Sign in", logout: "Sign out",
    err_login: "Wrong username or password. Use the teacher account the administrator created in the console (Schools → room → Teacher), not the Windows account.", err_many: "Too many failed attempts. Try again in 15 minutes.",
    username: "Username", password: "Password",
    hi_morning: "Good morning!", hi_day: "Hello!", hi_evening: "Good evening!",
    login_lead: "Sign in to see the computers in your classroom.", login_btn: "Enter the classroom",
    login_note: "Use the teacher account your administrator created for you.",
    board_title: "Your classroom", board_line: "at a glance", board_points: ["See which computers are online", "Lock every screen with one click", "Send a message to the whole class"],
    online_n: "%d of %d online", no_devices: "No computers in this classroom yet.",
    lock_class: "Lock the class", msg_class: "Message the class", unlock_all: "Unlock all",
    watch: "View screen", lock: "Lock", unlock: "Unlock", message: "Message",
    locked: "locked", offline: "offline", alert: "alert",
    lock_prompt: "Lock screen text (optional):",
    msg_prompt: "Message to the student:", msg_class_prompt: "Message to the whole class:",
    confirm_lock_class: "Lock the screens of the whole class?",
    confirm_unlock_all: "Unlock all computers in the class?",
    sent: "Sent", sent_n: "Sent to %d computers", done: "Done",
    live_waiting: "Waiting for a frame from the computer…",
    live_offline: "The computer is offline - no frame will arrive until it connects.",
    live_hint: "You are watching the screen live. The student sees a notice that the screen is being viewed.",
    close: "Close", ok: "OK", cancel: "Cancel", confirm_title: "Please confirm", no_classroom: "No classroom assigned. Please contact the administrator.",
    ago_s: "%d s ago", ago_m: "%d min ago", ago_h: "%d h ago", ago_d: "%d days ago", never: "never",
  },
};
let lang = localStorage.getItem("ag_lang") || "bg";
const t = (k) => (T[lang] && T[lang][k]) || k;

// ------------------------------------------------------------------ помощни
function h(tag, attrs, ...children) {
  const el = document.createElement(tag);
  for (const [k, v] of Object.entries(attrs || {})) {
    if (v === null || v === undefined || v === false) continue;
    if (k.startsWith("on")) el.addEventListener(k.slice(2), v);
    else if (k === "class") el.className = v;
    else if (k === "value") el.value = v;
    else if (k === "checked") el.checked = !!v;
    else el.setAttribute(k, v === true ? "" : v);
  }
  for (const c of children.flat()) {
    if (c === null || c === undefined || c === false) continue;
    el.append(c instanceof Node ? c : document.createTextNode(String(c)));
  }
  return el;
}
const $app = () => document.getElementById("app");
const TOKEN = () => localStorage.getItem("ag_teacher_token");

function toast(msg, err) {
  const el = document.getElementById("toast");
  el.textContent = msg;
  el.className = "toast" + (err ? " err" : "");
  clearTimeout(toast._t);
  toast._t = setTimeout(() => el.classList.add("hidden"), 3000);
}

// Диалози със стила на конзолата вместо системните confirm/prompt на браузъра
function modalAsk(opts) {
  return new Promise((resolve) => {
    let done = false;
    const finish = (v) => { if (done) return; done = true; document.removeEventListener("keydown", onKey); ov.remove(); resolve(v); };
    const onKey = (e) => {
      if (e.key === "Escape") finish(opts.cancelValue);
      else if (e.key === "Enter" && !opts.multiline) { const b = ov.querySelector("button.primary, button.danger"); if (b) { e.preventDefault(); b.click(); } }
    };
    const buttons = opts.buttons.map((b) => h("button", { class: b.class || "", onclick: () => finish(b.value) }, b.label));
    const ov = h("div", { class: "overlay", onclick: (e) => { if (e.target === ov) finish(opts.cancelValue); } },
      h("div", { class: "panel dialog ask" },
        opts.title ? h("h3", { style: "margin:0 0 10px" }, opts.title) : null,
        opts.body,
        h("div", { class: "row ask-actions" }, h("div", { class: "spacer" }), ...buttons)));
    document.body.append(ov);
    document.addEventListener("keydown", onKey);
    if (opts.focus) setTimeout(() => { opts.focus.focus(); if (opts.focus.select) opts.focus.select(); }, 30);
  });
}
function confirmDlg(msg, o) {
  o = o || {};
  return modalAsk({
    title: o.title || t("confirm_title"),
    body: h("p", { style: "margin:0;white-space:pre-wrap;line-height:1.5" }, msg),
    cancelValue: false,
    buttons: [{ label: o.cancel || t("cancel"), value: false }, { label: o.ok || t("ok"), class: o.danger ? "danger" : "primary", value: true }],
  });
}
function promptDlg(msg, def, o) {
  o = o || {};
  const inp = o.multiline ? h("textarea", { rows: 3, style: "width:100%;box-sizing:border-box" }) : h("input", { type: "text", style: "width:100%;box-sizing:border-box" });
  inp.value = def == null ? "" : def;
  return modalAsk({
    title: o.title || "",
    multiline: o.multiline,
    body: h("div", {}, msg ? h("p", { style: "margin:0 0 8px;white-space:pre-wrap;line-height:1.5" }, msg) : null, inp),
    cancelValue: null,
    focus: inp,
    buttons: [{ label: o.cancel || t("cancel"), value: null }, { label: o.ok || t("ok"), class: "primary", value: "\u0000ok" }],
  }).then((v) => (v === "\u0000ok" ? inp.value : null));
}

async function api(method, url, body) {
  const res = await fetch(url, {
    method,
    headers: Object.assign({ "Content-Type": "application/json" },
      TOKEN() ? { Authorization: "Bearer " + TOKEN() } : {}),
    body: body !== undefined ? JSON.stringify(body) : undefined,
  });
  if (res.status === 401 && !url.endsWith("/login")) { localStorage.removeItem("ag_teacher_token"); route(); throw new Error("401"); }
  const data = res.headers.get("content-type")?.includes("json") ? await res.json() : null;
  if (!res.ok) {
    const d = (data && data.detail) || res.statusText;
    const m = d === "wrong username or password" ? t("err_login") : d.startsWith("too many attempts") ? t("err_many") : d;
    toast(m, true); throw new Error(m);
  }
  return data;
}

function ago(iso) {
  if (!iso) return t("never");
  const s = Math.max(0, (Date.now() - new Date(iso).getTime()) / 1000);
  if (s < 60) return t("ago_s").replace("%d", Math.round(s));
  if (s < 3600) return t("ago_m").replace("%d", Math.round(s / 60));
  if (s < 86400) return t("ago_h").replace("%d", Math.round(s / 3600));
  return t("ago_d").replace("%d", Math.round(s / 86400));
}

// ------------------------------------------------------------------ вход
const BOARD_SVG = `<svg viewBox="0 0 320 150" xmlns="http://www.w3.org/2000/svg">
  <rect x="18" y="118" width="284" height="8" rx="3" fill="#8a5a2b"/>
  <g transform="translate(40 76)">
    <rect width="64" height="14" rx="2" fill="#d9653b"/><rect y="2" width="4" height="10" fill="#b44c27"/>
    <rect x="-4" y="14" width="72" height="14" rx="2" fill="#3f7fc4"/><rect x="-4" y="16" width="4" height="10" fill="#2f63a0"/>
    <rect x="4" y="28" width="60" height="14" rx="2" fill="#f2c14e"/><rect x="4" y="30" width="4" height="10" fill="#d6a332"/>
  </g>
  <g transform="translate(148 74)">
    <path d="M22 12c-8-6-22-2-22 14 0 14 10 30 22 26 12 4 22-12 22-26 0-16-14-20-22-14z" fill="#d94b3f"/>
    <path d="M22 12c1-6 4-10 9-12" stroke="#6b4423" stroke-width="3" fill="none" stroke-linecap="round"/>
    <path d="M24 8c6-6 14-5 16-2-5 4-11 5-16 2z" fill="#5aa055"/>
    <path d="M9 24c0-5 3-8 6-9" stroke="#fff" stroke-opacity=".5" stroke-width="3" fill="none" stroke-linecap="round"/>
  </g>
  <g transform="translate(212 100) rotate(-14)">
    <rect width="78" height="10" rx="2" fill="#f2c14e"/>
    <path d="M78 0l14 5-14 5z" fill="#f3d9b1"/><path d="M88 3.6l4 1.4-4 1.4z" fill="#333"/>
    <rect x="-8" width="8" height="10" rx="2" fill="#e8848f"/><rect x="-1" width="3" height="10" fill="#b9bfc7"/>
  </g>
</svg>`;

function viewLogin() {
  // Конзолата и страницата за учители са на един адрес, затова браузърът би попълнил
  // запазения администраторски акаунт. Полетата са readonly до фокус - тогава
  // автоматичното попълване не ги пипа - и се чистят, ако все пак е сложено нещо.
  const guard = (el) => {
    el.readOnly = true;
    el.addEventListener("focus", () => { el.readOnly = false; }, { once: true });
    setTimeout(() => { if (el.readOnly) el.value = ""; }, 300);
    return el;
  };
  const u = guard(h("input", { type: "text", name: "ag-teacher-user", autocomplete: "off", autocapitalize: "none", spellcheck: "false" }));
  const p = guard(h("input", { type: "password", name: "ag-teacher-pass", autocomplete: "new-password" }));
  const submit = async (e) => {
    e.preventDefault();
    try {
      const r = await api("POST", "/api/teacher/login", { username: u.value, password: p.value });
      localStorage.setItem("ag_teacher_token", r.token);
      route();
    } catch (err) {}
  };
  const hr = new Date().getHours();
  const hi = t(hr < 11 ? "hi_morning" : hr < 18 ? "hi_day" : "hi_evening");
  const art = h("div", { class: "tl-art", "aria-hidden": "true" });
  art.innerHTML = BOARD_SVG;
  const btn = h("button", { class: "primary tl-btn", type: "submit" }, t("login_btn"));
  $app().replaceChildren(h("div", { class: "tl-wrap" }, h("div", { class: "tl-card" },
    h("section", { class: "tl-board" },
      h("div", { class: "tl-chalk" },
        h("p", { class: "tl-chalk-title" }, t("board_title")),
        h("p", { class: "tl-chalk-line" }, t("board_line")),
        h("ul", {}, (T[lang] || T.bg).board_points.map((x) => h("li", {}, x)))),
      art),
    h("form", { class: "tl-form", onsubmit: submit },
      h("div", { class: "tl-brand" }, h("img", { class: "brand-mark", src: "/static/logo-mark.png", alt: "" }), h("span", { class: "brand-word" }, "Edu", h("b", {}, "Safe")), h("span", { class: "tl-role" }, t("role"))),
      h("h1", {}, hi),
      h("p", { class: "tl-lead" }, t("login_lead")),
      h("label", { class: "f" }, h("span", {}, t("username")), u),
      h("label", { class: "f" }, h("span", {}, t("password")), p),
      btn,
      h("p", { class: "tl-note" }, t("login_note"))))));
}

// ------------------------------------------------------------------ рамка
function header(me, online, total) {
  return h("header", {},
    h("div", { class: "logo" }, h("img", { class: "brand-mark", src: "/static/logo-mark.png", alt: "" }), h("span", { class: "brand-word" }, "Edu", h("b", {}, "Safe")),
      h("small", { class: "ver", style: "margin-left:8px" }, t("role"))),
    h("div", { class: "who" },
      h("b", {}, me.name || ""), me.classroom ? h("span", { class: "muted" }, " · " + me.classroom) : null),
    h("div", { class: "right" },
      h("span", { class: "muted small" }, t("online_n").replace("%d", online).replace("%d", total)),
      h("button", { class: "small", onclick: () => { lang = lang === "bg" ? "en" : "bg"; localStorage.setItem("ag_lang", lang); route(); } }, lang === "bg" ? "EN" : "BG"),
      h("button", { class: "small", onclick: async () => { try { await api("POST", "/api/teacher/logout"); } catch (e) {} localStorage.removeItem("ag_teacher_token"); route(); } }, t("logout"))));
}

async function classCommand(kind, payload) {
  const r = await api("POST", "/api/teacher/class/command", { kind, payload });
  toast(t("sent_n").replace("%d", r.sent || 0));
}
async function deviceCommand(id, kind, payload) {
  await api("POST", `/api/teacher/devices/${id}/command`, { kind, payload });
  toast(t("done"));
}

// ------------------------------------------------------------------ класът
let refreshTimer = null;

async function viewClass() {
  const me = await api("GET", "/api/teacher/me");
  const devices = await api("GET", "/api/teacher/devices");
  const online = devices.filter((d) => d.online).length;

  const hr = new Date().getHours();
  const greet = (lang === "bg" ? (hr < 11 ? "Добро утро" : hr < 18 ? "Добър ден" : "Добър вечер") : (hr < 11 ? "Good morning" : hr < 18 ? "Good afternoon" : "Good evening"))
    + (me.name ? ", " + me.name : "");
  const allLocked = online > 0 && devices.filter((d) => d.online).every((d) => d.locked);
  const hero = h("section", { class: "t-hero" },
    h("span", { class: "t-greet" }, greet),
    h("h1", {}, me.classroom || t("no_classroom")),
    h("span", { class: "t-sub" }, t("online_n").replace("%d", online).replace("%d", devices.length)));
  const toolbar = h("div", { class: "t-actions" },
    allLocked ? h("button", { class: "t-big t-unlock", onclick: async () => {
      await classCommand("unlock"); setTimeout(route, 400);
    } }, "🔓 " + t("unlock_all")) : null,
    allLocked ? null : h("button", { class: "t-big primary", disabled: !devices.length, onclick: async () => {
      if (!(await confirmDlg(t("confirm_lock_class")))) return;
      const txt = await promptDlg(t("lock_prompt"), ""); if (txt === null) return;
      await classCommand("lock", txt || undefined);
    } }, "🔒 " + t("lock_class")),
    h("div", { class: "t-row" },
    h("button", { onclick: async () => {
      const txt = await promptDlg(t("msg_class_prompt"), ""); if (!txt) return;
      await classCommand("message", txt);
    } }, "✉ " + t("msg_class")),
    h("button", { onclick: async () => {
      if (!(await confirmDlg(t("confirm_unlock_all")))) return;
      await classCommand("unlock");
      setTimeout(route, 400);
    } }, "🔓 " + t("unlock_all"))));

  const grid = devices.length
    ? h("div", { class: "scards" }, devices.map((d) => deviceCard(d)))
    : h("div", { class: "empty" }, me.classroom ? t("no_devices") : t("no_classroom"));

  $app().replaceChildren(header(me, online, devices.length), h("main", { class: "t-main" }, hero, toolbar, grid));

  clearTimeout(refreshTimer);
  refreshTimer = setTimeout(() => { if (TOKEN() && !document.querySelector(".overlay")) route(); }, 10000);
}

function deviceCard(d) {
  const tags = [];
  if (!d.online) tags.push(h("span", { class: "tag" }, t("offline")));
  if (d.locked) tags.push(h("span", { class: "tag bad" }, "🔒 " + t("locked")));
  if (d.alert) tags.push(h("span", { class: "tag warn" }, "⚠ " + t("alert")));

  const watch = h("button", { class: "small", disabled: !d.online, onclick: () => liveDialog(d.id, d.computer || d.id, d.online) },
    "🖥 " + t("watch"));
  const lockBtn = d.locked
    ? h("button", { class: "small", onclick: async () => { await deviceCommand(d.id, "unlock"); setTimeout(route, 400); } }, "🔓 " + t("unlock"))
    : h("button", { class: "small", onclick: async () => {
        const txt = await promptDlg(t("lock_prompt"), ""); if (txt === null) return;
        await deviceCommand(d.id, "lock", txt || undefined); setTimeout(route, 400);
      } }, "🔒 " + t("lock"));
  const msgBtn = h("button", { class: "small", onclick: async () => {
    const txt = await promptDlg(t("msg_prompt"), ""); if (!txt) return;
    await deviceCommand(d.id, "message", txt);
  } }, "✉");

  return h("div", { class: "scard" + (d.online ? "" : " off") },
    h("div", { class: "thumb", onclick: d.online ? () => liveDialog(d.id, d.computer || d.id, d.online) : null },
      d.locked ? h("div", { class: "ph" }, "🔒") : d.alert ? h("div", { class: "ph warn" }, "⚠") : h("div", { class: "ph" }, d.online ? "🖥" : "—")),
    h("div", { class: "meta" },
      h("div", { class: "row", style: "gap:7px;align-items:center" },
        h("span", { class: "dot" + (d.online ? " on" : "") }),
        h("b", { style: "font-size:14px" }, d.computer || d.id)),
      tags.length ? h("div", { class: "row", style: "gap:5px;margin-top:5px" }, tags) : h("div", { class: "muted small", style: "margin-top:5px" }, ago(d.last_seen))),
    h("div", { class: "cbtns" }, watch, lockBtn, msgBtn));
}

// ------------------------------------------------------------------ жив екран
async function liveDialog(id, name, online) {
  try { await api("POST", `/api/teacher/devices/${id}/screen/start`); } catch (e) { return; }
  const img = h("img", { style: "max-width:100%;max-height:68vh;border-radius:8px;display:none;background:#0b1220" });
  const status = h("div", { class: "muted small" }, online ? t("live_waiting") : t("live_offline"));
  let timer = null, curUrl = null, stopped = false;
  const close = async () => {
    if (stopped) return; stopped = true;
    clearInterval(timer);
    if (curUrl) URL.revokeObjectURL(curUrl);
    ov.remove();
    try { await api("POST", `/api/teacher/devices/${id}/screen/stop`); } catch (e) {}
    route();
  };
  const tick = async () => {
    try {
      const res = await fetch(`/api/teacher/devices/${id}/screen`, { headers: { Authorization: "Bearer " + TOKEN() } });
      if (res.status === 200) {
        const url = URL.createObjectURL(await res.blob());
        img.src = url; img.style.display = "block"; status.style.display = "none";
        if (curUrl) URL.revokeObjectURL(curUrl);
        curUrl = url;
      }
    } catch (e) {}
  };
  timer = setInterval(tick, 350);
  const ov = h("div", { class: "overlay", onclick: (e) => { if (e.target === ov) close(); } },
    h("div", { class: "panel dialog", style: "width:min(960px,100%)" },
      h("div", { class: "row" }, h("h3", { style: "margin:0" }, "🖥 " + name), h("div", { class: "spacer" }), h("button", { onclick: close }, "✕")),
      h("p", { class: "muted small" }, t("live_hint")),
      status, img,
      h("div", { class: "row", style: "margin-top:10px" }, h("div", { class: "spacer" }), h("button", { class: "primary", onclick: close }, t("close")))));
  document.body.append(ov);
}

// ------------------------------------------------------------------ рутер
async function route() {
  document.documentElement.lang = lang;
  if (!TOKEN()) { clearTimeout(refreshTimer); return viewLogin(); }
  try { await viewClass(); } catch (e) { if (e.message !== "401") console.error(e); }
}
route();
