// EduSafe Console - „Табло“ и „Кабинет на живо“.
// © NV Technology LTD & TSN
"use strict";

const DT = {
  bg: {
    hi_morning: "Добро утро", hi_day: "Добър ден", hi_evening: "Добър вечер",
    calm: "Всичко е спокойно.", alerts_wait: "%d сигнала за последните 24 часа.", alert_wait1: "1 сигнал за последните 24 часа.",
    audit_rooms: "%d кабинета са в режим наблюдение.", audit_room1: "1 кабинет е в режим наблюдение.",
    msg_all: "Съобщение до всички", install_pc: "Инсталирай компютър",
    k_online: "Компютри на линия", k_of: "от", k_blocked: "Спрени програми (24 ч)", k_blocked_note: "Неразрешени програми, спрени на компютрите",
    k_alerts: "Сигнали (24 ч)", k_review: "Прегледай →", k_none: "Няма нови",
    k_license: "Лицензи", k_lic_ok: "%a от %b училища с валиден лиценз", k_lic_next: "Най-скоро изтича: %s", k_lic_none: "Няма издадени лицензи",
    rooms: "Кабинети", all_schools: "Училища", no_rooms: "Още няма кабинети. Инсталирайте компютър и изберете кабинет.",
    on_of: "%a от %b на линия", mode_enf: "Блокиране", mode_aud: "Наблюдение", mode_mix: "Смесен",
    recent: "Последни сигнали", all_alerts: "Всички", no_alerts: "Няма сигнали. Чудесно!",
    ev_keyword: "Забранена дума", ev_web: "Забранен сайт",
    attn: "Компютри, които искат внимание", attn_none: "Всички компютри са наред.",
    a_offline: "Извън линия от %s", a_old: "Стара версия (%s)", a_audit: "В режим наблюдение – нищо не се спира",
    open: "Отвори", room_word: "кабинет",
    teacher: "Учител", no_teacher: "без учител",
    lock_all: "Заключи всички", unlock_all: "Отключи всички", message: "Съобщение", rules: "Правила на кабинета",
    locked_note: "Компютрите в кабинета са заключени. Учениците виждат екрана за заключване.",
    tab_pcs: "Компютри", tab_rules: "Разрешени програми и уеб филтър", tab_events: "Събития",
    pc_offline: "Извън линия", pc_free: "Никой не е влязъл", pc_locked: "Заключен", pc_watch: "Гледай екрана",
    pc_seen: "Последно: %s", no_pcs: "В този кабинет още няма компютри.",
    confirm_lock: "Да се заключат ли всички компютри в кабинета?", mode_line: "режим",
  },
  en: {
    hi_morning: "Good morning", hi_day: "Good afternoon", hi_evening: "Good evening",
    calm: "All is calm.", alerts_wait: "%d alerts in the last 24 hours.", alert_wait1: "1 alert in the last 24 hours.",
    audit_rooms: "%d classrooms are in audit mode.", audit_room1: "1 classroom is in audit mode.",
    msg_all: "Message everyone", install_pc: "Install a computer",
    k_online: "Computers online", k_of: "of", k_blocked: "Programs stopped (24 h)", k_blocked_note: "Unapproved programs stopped on computers",
    k_alerts: "Alerts (24 h)", k_review: "Review →", k_none: "None new",
    k_license: "Licences", k_lic_ok: "%a of %b schools with a valid licence", k_lic_next: "Expires soonest: %s", k_lic_none: "No licences issued",
    rooms: "Classrooms", all_schools: "Schools", no_rooms: "No classrooms yet. Install a computer and choose a classroom.",
    on_of: "%a of %b online", mode_enf: "Enforce", mode_aud: "Audit", mode_mix: "Mixed",
    recent: "Recent alerts", all_alerts: "All", no_alerts: "No alerts. Great!",
    ev_keyword: "Blocked word", ev_web: "Blocked site",
    attn: "Computers needing attention", attn_none: "All computers are fine.",
    a_offline: "Offline since %s", a_old: "Old version (%s)", a_audit: "Audit mode – nothing is stopped",
    open: "Open", room_word: "classroom",
    teacher: "Teacher", no_teacher: "no teacher",
    lock_all: "Lock all", unlock_all: "Unlock all", message: "Message", rules: "Classroom rules",
    locked_note: "The computers in this classroom are locked. Students see the lock screen.",
    tab_pcs: "Computers", tab_rules: "Allowed programs & web filter", tab_events: "Events",
    pc_offline: "Offline", pc_free: "Nobody signed in", pc_locked: "Locked", pc_watch: "Watch screen",
    pc_seen: "Last seen: %s", no_pcs: "No computers in this classroom yet.",
    confirm_lock: "Lock every computer in this classroom?", mode_line: "mode",
  },
};
const dt = (k) => (DT[lang] || DT.bg)[k] || DT.bg[k] || k;
const ICO = {
  lock: '<rect x="5" y="11" width="14" height="10" rx="2"/><path d="M8 11V7a4 4 0 0 1 8 0v4"/>',
  unlock: '<rect x="5" y="11" width="14" height="10" rx="2"/><path d="M8 11V7a4 4 0 0 1 7.5-2"/>',
  msg: '<path d="M4 5h16v11H8l-4 4z"/>',
  plus: '<path d="M12 5v14M5 12h14"/>',
  eye: '<path d="M2 12s3.6-7 10-7 10 7 10 7-3.6 7-10 7S2 12 2 12z"/><circle cx="12" cy="12" r="3"/>',
  screen: '<rect x="3" y="4" width="18" height="12" rx="1.5"/><path d="M8 20h8M12 16v4"/>',
};
const ico = (k) => svgEl("btn-ic", ICO[k]);
const fmtN = (s, a, b) => s.replace("%a", a).replace("%b", b).replace("%d", a).replace("%s", a);

function roomMode(devs) {
  if (!devs.length) return null;
  const enf = devs.filter((d) => d.enforce).length;
  return enf === devs.length ? "enf" : enf === 0 ? "aud" : "mix";
}
function modePill(m) {
  return m ? h("span", { class: "mode-pill " + m }, dt(m === "enf" ? "mode_enf" : m === "aud" ? "mode_aud" : "mode_mix")) : null;
}
function dotFor(d) { return h("i", { class: !d.online ? "" : d.locked ? "lock" : d.enforce ? "on" : "aud", title: d.computer || "" }); }
function hhmm(iso) {
  const d = new Date(iso); if (isNaN(d)) return "";
  const today = new Date().toDateString() === d.toDateString();
  return today ? d.toLocaleTimeString(lang === "bg" ? "bg-BG" : "en-GB", { hour: "2-digit", minute: "2-digit" })
    : d.toLocaleDateString(lang === "bg" ? "bg-BG" : "en-GB", { day: "2-digit", month: "2-digit" });
}
function evTitle(e) {
  if (e.action === "Keyword") return dt("ev_keyword") + (e.keyword ? ": " + e.keyword : "");
  let host = e.url || "";
  try { host = new URL(e.url).hostname; } catch (x) {}
  return dt("ev_web") + (host ? ": " + host : "");
}
function teacherOf(teachers, gid) {
  const te = teachers.filter((x) => String(x.group_id) === String(gid));
  return te.length ? te.map((x) => x.name || x.username).join(", ") : null;
}

async function viewDashboard() {
  const [ov, groups, devices, events, clients, teachers] = await Promise.all([
    api("GET", "/api/admin/overview"), api("GET", "/api/admin/groups"), api("GET", "/api/admin/devices"),
    api("GET", "/api/admin/events?action=web&limit=6"), api("GET", "/api/admin/clients"),
    api("GET", "/api/admin/teachers").catch(() => [])]);
  const user = localStorage.getItem("ag_user") || "admin";
  const hr = new Date().getHours();
  const hi = dt(hr < 11 ? "hi_morning" : hr < 18 ? "hi_day" : "hi_evening");
  const byGroup = {};
  devices.forEach((d) => { (byGroup[d.group_id] = byGroup[d.group_id] || []).push(d); });
  const auditRooms = groups.filter((g) => { const m = roomMode(byGroup[g.id] || []); return m === "aud" || m === "mix"; }).length;
  const lead = [ov.alerts24h ? (ov.alerts24h === 1 ? dt("alert_wait1") : fmtN(dt("alerts_wait"), ov.alerts24h)) : "",
    auditRooms ? (auditRooms === 1 ? dt("audit_room1") : fmtN(dt("audit_rooms"), auditRooms)) : ""].filter(Boolean).join(" ") || dt("calm");
  const date = new Date().toLocaleDateString(lang === "bg" ? "bg-BG" : "en-GB", { weekday: "long", day: "numeric", month: "long" });

  const sendAll = (kind, payload) => api("POST", "/api/admin/commands", { kind, payload, device_ids: devices.map((d) => d.id) });
  const install = () => { if (clients.length === 1) installDialog(clients[0]); else location.hash = "#/help"; };
  const head = h("div", { class: "page-head" },
    h("div", { class: "ph-txt" },
      h("span", { class: "ph-sub" }, date.charAt(0).toUpperCase() + date.slice(1)),
      h("h1", {}, hi + ", " + user),
      h("p", { class: "ph-lead" }, lead)),
    h("div", { class: "ph-actions" },
      h("button", { class: "big-btn", disabled: !devices.length, onclick: () => runAction("message", sendAll) }, ico("msg"), dt("msg_all")),
      h("button", { class: "big-btn primary", onclick: install }, ico("plus"), dt("install_pc"))));

  // лицензи
  const lics = clients.map((c) => c.license).filter((l) => l && l.valid);
  const okLic = lics.filter((l) => l.status !== "Expired" && !(typeof l.days_left === "number" && l.days_left < 0));
  const nextExp = okLic.filter((l) => l.Expires).sort((a, b) => String(a.Expires).localeCompare(String(b.Expires)))[0];
  const pct = ov.devices ? Math.round(ov.online * 100 / ov.devices) : 0;
  const kpis = h("section", { class: "kpis", "aria-label": "Summary" },
    h("div", { class: "kpi" }, h("span", { class: "k-label" }, dt("k_online")),
      h("span", { class: "k-val" }, String(ov.online), " ", h("small", {}, dt("k_of") + " " + ov.devices)),
      h("div", { class: "k-bar" }, h("i", { style: "width:" + pct + "%" }))),
    h("a", { class: "kpi", href: "#/events?f=Blocked" }, h("span", { class: "k-label" }, dt("k_blocked")),
      h("span", { class: "k-val" }, String(ov.blocked24h)), h("span", { class: "k-note" }, dt("k_blocked_note"))),
    h("a", { class: "kpi" + (ov.alerts24h ? " warm" : ""), href: "#/alerts" }, h("span", { class: "k-label" }, dt("k_alerts")),
      h("span", { class: "k-val" }, String(ov.alerts24h)), h("span", { class: "k-note" }, ov.alerts24h ? dt("k_review") : dt("k_none"))),
    h("a", { class: "kpi", href: "#/licenses" }, h("span", { class: "k-label" }, dt("k_license")),
      h("span", { class: "k-val sm" }, clients.length ? fmtN(dt("k_lic_ok"), okLic.length, clients.length) : dt("k_lic_none")),
      h("span", { class: "k-note" }, nextExp ? fmtN(dt("k_lic_next"), nextExp.Expires) : "")));

  // кабинети
  const multi = clients.length > 1;
  const rooms = groups.length
    ? h("div", { class: "rooms" }, groups.map((g) => {
        const ds = byGroup[g.id] || [];
        const on = ds.filter((d) => d.online).length;
        return h("a", { class: "room-card", href: "#/room/" + g.id },
          h("div", { class: "rc-top" }, h("span", { class: "rc-name" }, g.name), modePill(roomMode(ds))),
          multi ? h("span", { class: "rc-school" }, g.client_name) : null,
          h("div", { class: "pc-dots" }, ds.map(dotFor)),
          h("div", { class: "rc-foot" }, h("span", {}, fmtN(dt("on_of"), on, ds.length)),
            h("span", {}, teacherOf(teachers, g.id) || dt("no_teacher"))));
      }))
    : h("div", { class: "empty-box" }, dt("no_rooms"));

  const feed = h("div", { class: "feed" }, events.length ? events.map((e) => h("div", { class: "feed-item" },
    h("span", { class: "fi-dot" }),
    h("div", { class: "fi-txt" }, h("b", {}, evTitle(e)), h("span", {}, [e.computer, e.group_name].filter(Boolean).join(" · "))),
    h("span", { class: "fi-time" }, hhmm(e.time)))) : h("div", { class: "feed-empty" }, dt("no_alerts")));

  // компютри, които искат внимание
  const day = Date.now() - 24 * 3600 * 1000;
  const attn = [];
  devices.forEach((d) => {
    const seen = d.last_seen ? new Date(d.last_seen).getTime() : 0;
    if (!d.online && seen < day) attn.push([d, h("span", { class: "attn-txt" }, fmtN(dt("a_offline"), d.last_seen ? hhmm(d.last_seen) : "—"))]);
    else if (VERSION_RAW && d.agent_version && d.agent_version !== VERSION_RAW) attn.push([d, fmtN(dt("a_old"), d.agent_version)]);
    else if (d.online && !d.enforce) attn.push([d, dt("a_audit")]);
  });
  const attnBox = attn.length
    ? h("div", { class: "tbl-box" }, h("table", {},
        h("thead", {}, h("tr", {}, [t("computer"), dt("room_word"), "", t("last_seen"), ""].map((x, i) => h("th", { scope: "col", style: ["width:24%", "width:22%", "width:32%", "width:14%", "width:8%"][i] }, x)))),
        h("tbody", {}, attn.slice(0, 12).map(([d, why]) => h("tr", {},
          h("th", { scope: "row" }, d.computer || d.id), h("td", {}, d.group_name || "—"), h("td", {}, why),
          h("td", {}, d.last_seen ? ago(d.last_seen) : "—"), h("td", {}, h("a", { href: "#/device/" + encodeURIComponent(d.id) }, dt("open"))))))))
    : h("div", { class: "empty-box" }, dt("attn_none"));

  layout("dashboard", [head, kpis,
    h("div", { class: "dash-cols" },
      h("section", { class: "c-main" }, h("div", { class: "sec-head" }, h("h2", {}, dt("rooms")), h("a", { href: "#/clients" }, dt("all_schools"))), rooms),
      h("section", { class: "c-side" }, h("div", { class: "sec-head" }, h("h2", {}, dt("recent")), h("a", { href: "#/alerts" }, dt("all_alerts"))), feed)),
    h("section", { class: "dash-cols", style: "flex-direction:column;align-items:stretch;gap:14px" }, h("div", { class: "sec-head" }, h("h2", {}, dt("attn"))), attnBox)]);
}

async function viewRoom(gid) {
  const [groups, devices, teachers] = await Promise.all([
    api("GET", "/api/admin/groups"), api("GET", "/api/admin/devices?group_id=" + encodeURIComponent(gid)),
    api("GET", "/api/admin/teachers").catch(() => [])]);
  const g = groups.find((x) => String(x.id) === String(gid));
  if (!g) { location.hash = "#/dashboard"; return; }
  const on = devices.filter((d) => d.online);
  const allLocked = on.length > 0 && on.every((d) => d.locked);
  const mode = roomMode(devices);
  const send = (kind, payload) => api("POST", `/api/admin/groups/${g.id}/commands`, { kind, payload });
  const later = () => setTimeout(() => { if ((location.hash || "").startsWith("#/room/")) route(); }, 1500);
  const lockBtn = allLocked
    ? h("button", { class: "big-btn", style: "background:#166534;border-color:#166534;color:#fff", onclick: async () => { await send("unlock"); toast(t("sent")); later(); } }, ico("unlock"), dt("unlock_all"))
    : h("button", { class: "big-btn primary", disabled: !devices.length, onclick: async () => {
        if (!(await confirmDlg(dt("confirm_lock")))) return;
        const txt = await promptDlg(t("lock_prompt"), ""); if (txt === null) return;
        await send("lock", txt || undefined); toast(t("sent")); later();
      } }, ico("lock"), dt("lock_all"));
  const teacher = teacherOf(teachers, g.id);
  const sub = [teacher ? dt("teacher") + ": " + teacher : dt("no_teacher"), fmtN(dt("on_of"), on.length, devices.length)].join(" · ");

  const tiles = devices.length ? h("div", { class: "pcs" }, devices.map((d) => {
    const st = !d.online ? "off" : d.locked ? "lock" : d.enforce ? "" : "aud";
    const user = d.info && d.info.ActiveUser;
    const screen = h("button", { class: "pc-screen " + st, type: "button", disabled: !d.online,
        "aria-label": dt("pc_watch") + " – " + (d.computer || d.id),
        onclick: () => liveScreenDialog(d.id, d.computer || d.id, d.online) },
      d.locked && d.online ? ico("lock") : h("span", { class: "ps-user" }, !d.online ? dt("pc_offline") : (user || dt("pc_free"))),
      d.online ? h("span", { class: "ps-hint" }, ico("eye"), dt("pc_watch")) : null);
    return h("div", { class: "pc" + (d.online ? "" : " off") }, screen,
      h("div", { class: "pc-row" }, h("span", { class: "st-dot " + (d.online ? (d.enforce ? "on" : "aud") : "") }),
        h("b", {}, h("a", { href: "#/device/" + encodeURIComponent(d.id) }, d.computer || d.id))),
      h("span", { class: "pc-note" }, d.locked && d.online ? dt("pc_locked") : !d.online ? fmtN(dt("pc_seen"), d.last_seen ? ago(d.last_seen) : "—")
        : (d.info && d.info.LocalIp) || ""));
  })) : h("div", { class: "empty-box" }, dt("no_pcs"));

  layout("dashboard", [
    h("nav", { class: "crumbs", "aria-label": "breadcrumbs" }, h("a", { href: "#/dashboard" }, t("nav_dashboard")), h("span", {}, "/"),
      h("a", { href: "#/client/" + g.client_id }, g.client_name), h("span", {}, "/"), h("b", { style: "color:var(--text)" }, g.name)),
    h("div", { class: "page-head" },
      h("div", { class: "ph-txt" }, h("h1", {}, g.name), h("span", { class: "ph-lead" }, sub, mode ? [" · " + dt("mode_line") + " ", modePill(mode)] : null)),
      h("div", { class: "ph-actions" },
        h("button", { class: "big-btn", disabled: !devices.length, onclick: () => runAction("message", send) }, ico("msg"), dt("message")),
        h("a", { class: "btn big-btn", href: "#/group/" + g.id }, dt("rules")),
        lockBtn)),
    allLocked ? h("div", { class: "notice", role: "status" }, dt("locked_note")) : null,
    h("nav", { class: "subtabs" }, h("a", { class: "on", href: "#/room/" + g.id, "aria-current": "page" }, dt("tab_pcs")),
      h("a", { href: "#/group/" + g.id }, dt("tab_rules")), h("a", { href: "#/events" }, dt("tab_events"))),
    tiles]);
}
