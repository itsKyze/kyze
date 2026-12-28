"use strict";
document.addEventListener("mousedown", (e) => {
  if (e.button !== 0) return;
  const zone = e.target.closest?.(".top,.sidebar .brand");
  if (!zone || e.target.closest?.("button,a,input,select,summary,.win-controls")) return;
  api("winDrag").catch(() => {});
});
document.addEventListener("dblclick", (e) => {
  const zone = e.target.closest?.(".top");
  if (!zone || e.target.closest?.("button,a,input,select,summary,.win-controls")) return;
  api("winMax").catch(() => {});
});
document.addEventListener("click", (e) => {
  const r = e.target.closest?.('[data-act="openRepo"]');
  if (r) {
    api("visit", { value: repoUrl }).catch((err) => notify(errorText(err)));
    return;
  }
  const q = e.target.closest?.('[data-act="quitApp"]');
  if (q) {
    api("winClose").catch(() => {});
    return;
  }
  const w = e.target.closest?.("#winMin,#winMax,#winClose");
  if (!w) return;
  api(w.id).catch(() => {});
});
const $ = (id) => document.getElementById(id),
  L = loc14;
const gtx1650 = {
  resolution: "1280x720",
  upscaler: "xess",
  upscaler_mode: "default",
  frame_generation: "2x",
  frame_generator: "xess",
  taa: "0",
  motion_blur: "off",
  motion_blur_limit: "0",
  texture_quality: "low",
  rt_directional_shadows: "off",
  rt_local_shadows: "off",
  bvh_quality: "low",
  gamma: "30",
  texture_detail: "2 levels down",
  reflex: "boost",
  depth_of_field: "off",
  vignette: "off",
  aim_vignette: "off",
  heat_haze: "off",
  draw_scale: "25%",
  crowd_density: "0%",
  traffic_density: "0%",
  scaling_mode: "default",
  sync_interval: "0",
  first_person: "off",
  display_mode: "default",
  motion_blur_scale: "default",
  max_tex_upgrades_per_frame: "1",
  lod_scale: "0.25",
  grass_lod: "0.0",
  small_cull_threshold: "2",
  tree_quality: "low",
  imposter_quality: "low",
  vehicle_hd_count: "0",
  shadow_grass_shadows: "low",
  shadow_particle_shadows: "off",
  shadow_long_shadows: "off",
  shadow_soft_shadows: "low",
  directional_shadow_quality: "low",
  local_shadow_quality: "low",
  global_illumination_quality: "low",
  lighting_quality: "low",
  reflection_quality: "low",
  mirror_quality: "low",
  volumetrics_quality: "low",
  volumetrics_lighting_quality: "low",
  water_quality: "low",
  water_lighting_quality: "low",
  water_simulation_quality: "low",
  subsurface_scatter_quality: "low",
  particle_quality: "low",
  decal_quality: "low",
  rt_lod_light_shadows: "off",
  rt_dynamic_shadows: "off",
  ssro_sample_count: "1",
  tessellation: "low",
  alpha_transmission: "low",
  decoration_resolution_shift: "2",
  deepsurface_quality: "low",
  directional_screen_space_shadow_quality: "0",
  fur_display_quality: "low",
  hair_gpu_memory_budget: "low",
  hair_simulation_quality: "low",
  tex_lod_scale_global: "1",
  tex_lod_scale_mat_med: "0.125",
  tex_lod_scale_mat_low: "0.25",
  tex_lod_scale_mat_high: "0.0625",
  tex_lod_scale_buildings: "0.5",
  tex_lod_scale_objects: "0.25",
  tex_lod_scale_hd: "0.25",
  tex_lod_scale_orphan_hd: "0.25",
  tex_lod_scale_lod: "0.5",
  tex_lod_scale_slod1: "1",
  tex_lod_scale_slod2: "2",
  tex_lod_scale_slod3: "4",
  tex_lod_scale_slod4: "8",
  texture_streaming_quality: "low",
  lens_flares_screen_res_div_exponent: "4",
  ped_max_texture_quality: "low",
  ped_prop_max_texture_quality: "low",
  pom_quality: "low",
  shadow_alpha_shadow_quality: "low",
  shadow_alpha_tinted_shadows: "off",
  tree_tessellation_enabled: "off",
  vehicle_lod_bias: "2",
  vehicle_max_texture_quality: "low",
  water_reflection_res_x: "128",
  water_reflection_res_y: "64",
  water_reflection_ssr: "off",
  water_surface_wave_sim_quality: "low",
  water_tessellation_quality: "low",
  weapon_max_texture_quality: "low",
  world_height_shadow_quality: "0",
  map_msaa: "off",
  vrs_enabled: "on",
  timecycle_quality: "low",
  manual_mip_bias: "2",
  volumetrics_raymarch_resolution_unclamped: "off",
  damage_models_enabled: "off",
  async_compute_enabled: "off",
  desired_fps: "30",
  frame_rate: "60",
  stream_budget: "1700",
};
const importedKeys = [
  "resolution",
  "upscaler",
  "upscaler_mode",
  "frame_generation",
  "frame_generator",
  "taa",
  "motion_blur",
  "motion_blur_limit",
  "texture_quality",
  "rt_directional_shadows",
  "rt_local_shadows",
  "bvh_quality",
  "gamma",
  "texture_detail",
  "upscaler_sharpening",
  "nvapi_cvv",
  "scaling_mode",
  "first_person",
  "reflex",
  "draw_scale",
  "crowd_density",
  "traffic_density",
  "sync_interval",
  "depth_of_field",
  "upscaler_sharpener",
  "motion_blur_scale",
  "vignette",
  "aim_vignette",
  "dark_edges",
  "heat_haze",
  "display_mode",
  "texture_upgrades_a_frame",
  "object_detail_distance",
  "grass_lod",
  "small_cull_threshold",
  "tree_quality",
  "imposter_quality",
  "vehicle_hd_count",
  "shadow_grass_shadows",
  "shadow_particle_shadows",
  "shadow_long_shadows",
  "shadow_soft_shadows",
  "directional_shadow_quality",
  "local_shadow_quality",
  "global_illumination_quality",
  "lighting_quality",
  "reflection_quality",
  "mirror_quality",
  "volumetrics_quality",
  "volumetrics_lighting_quality",
  "water_quality",
  "water_lighting_quality",
  "water_simulation_quality",
  "subsurface_scatter_quality",
  "particle_quality",
  "decal_quality",
  "rt_lod_light_shadows",
  "rt_dynamic_shadows",
  "ssro_sample_count",
  "deepsurface_quality",
  "alpha_transmission",
  "water_reflection_res_x",
  "water_reflection_res_y",
  "water_reflection_ssr",
  "water_surface_wave_sim_quality",
  "people_texture_limit",
  "people_props_texture_limit",
  "sharpen_intensity",
  "lod_scale",
  "tex_lod_scale_global",
  "tex_lod_scale_mat_low",
  "tex_lod_scale_objects",
  "tex_lod_scale_hd",
  "tex_lod_scale_lod",
  "tex_lod_scale_slod1",
  "tex_lod_scale_slod2",
  "tex_lod_scale_slod4",
  "tex_lod_scale_slod3",
  "max_tex_upgrades_per_frame",
  "ped_max_texture_quality",
  "ped_prop_max_texture_quality",
  "pom_quality",
  "vehicle_max_texture_quality",
];
const token = location.hash.slice(1);
document.title = "KyzeLauncher";
let S,
  P,
  H,
  lang = "en",
  page = "home",
  device = "",
  toastTimer,
  polling = false,
  busy = false,
  closing = false;
let gfx = null,
  draft = {},
  previousDraft = null,
  tab = "performance",
  storage = null,
  drive = "",
  logs = null,
  photo = "";
const nameOf = (k) =>
  nav
    .flatMap((g) => g[1])
    .filter((x) => x[0] === k)
    .map((x) => t(navEN[x[1]]))[0];
const button = (key, label, icon = "", cls = "", aria = "") =>
  `<button type="button"${
    aria ? ' aria-label="' + esc(aria) + '"' : ""
  } data-act="${key}" class="${cls}">${icon ? ic(icon) : ""}${label}</button>`;
const actions = (...a) => '<div class="actions">' + a.join("") + "</div>";
const sub = (s) => '<div class="btext">' + s + "</div>";
const row = (k, d, v = "") =>
  `<div class="setting"><div><strong>${k}</strong>${sub(d)}</div>${v}</div>`;
const choice = (k, b, label) =>
  `<button class="toggle ${
    b ? "on" : ""
  }" role="switch" aria-label="${label}" aria-checked="${b}" data-act="${k}"></button>`;
const saveText = () => L("Save"),
  cancel = () => L("Cancel");
const folder = (k, title) =>
  button("folder-" + k, title || L("Open folder"), "install");
const link = (url, title) =>
  `<a class="release-link" href="${url}" rel="noopener noreferrer" target="_blank">${title} ${ic(
    "external"
  )}</a>`;
const unavailable = () => L("Unavailable");
const introLabel = () => t("Game intro");
function notify(s) {
  const n = $("modal").open ? $("errorBox") : $("toast");
  if (!n) return;
  n.textContent = s;
  n.classList.add("visible");
  clearTimeout(toastTimer);
  toastTimer = setTimeout(() => {
    n.classList.remove("visible");
    n.textContent = "";
  }, 5500);
}
async function api(action, data = {}) {
  const r = await fetch("/api", {
    method: "POST",
    headers: {
      "X-Kyze": token,
      "Content-Type": "application/json",
    },
    body: JSON.stringify({
      action,
      ...data,
    }),
  });
  if (!r.ok) throw Error("HTTP " + r.status);
  const value = await r.json();
  if (value.error) throw Error(value.error);
  return value;
}
function errorText(err, L = loc14) {
  const errors = {
    ...moreErrors(L),
    EMPTY: L("Folder empty or missing."),
    PROFILE: L("Select one 7952987A profile."),
    PATH: L("Check port and game folders."),
    BUSY: L("Wait for startup or close the game."),
    STALE: L("File changed. Reload before editing."),
    FOLDER: L("Folder not found."),
    INTRO: L("This script lacks intro support."),
  };
  const key = err.message.split(" • ")[0];
  if (key === "Confirm") return labelFor("Confirm the action to continue.");
  if (["Action", "Setting", "lang", "minimize"].includes(key))
    return labelFor(
      "Could not apply this option. Reload the page and try again."
    );
  if (["kyze.cmd", "game_scarlett_master.exe", "game-dir.txt"].includes(key))
    return key + " · " + labelFor("Check the file path and try again.");
  if (err.message.includes("invalid time"))
    return labelFor(
      "The playtime in preferences.txt is invalid. The original file was kept."
    );
  return Object.hasOwn(errors, key) ? errors[key] : err.message;
}
function load(s) {
  S = s;
  P = s.prefs;
  lang = P.lang;
  H = s.pulse;
}
function closeAllSelects(except = null) {
  document.querySelectorAll(".kselect.open").forEach((el) => {
    if (el !== except) el.classList.remove("open", "up");
  });
}
document.addEventListener("click", (e) => {
  if (!e.target.closest?.(".kselect")) closeAllSelects();
});
document.addEventListener("keydown", (e) => {
  if (e.key === "Escape") closeAllSelects();
});
function enhanceSelects(root) {
  if (!root || !root.querySelectorAll) return;
  root.querySelectorAll("select").forEach((sel) => {
    if (sel.dataset.enhanced === "1") return;
    sel.dataset.enhanced = "1";
    const wrap = document.createElement("div");
    wrap.className = "kselect";
    sel.parentNode.insertBefore(wrap, sel);
    wrap.appendChild(sel);
    sel.classList.add("kselect-native");
    sel.tabIndex = -1;
    const btn = document.createElement("button");
    btn.type = "button";
    btn.className = "kselect-btn";
    const currentOpt = sel.options[sel.selectedIndex] || sel.options[0];
    btn.innerHTML = `<span class="kselect-label">${esc(currentOpt ? currentOpt.textContent : "")}</span><svg class="kselect-arrow" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round" stroke-linejoin="round"><polyline points="6 9 12 15 18 9"/></svg>`;
    const menu = document.createElement("div");
    menu.className = "kselect-menu";
    Array.from(sel.options).forEach((opt) => {
      const item = document.createElement("button");
      item.type = "button";
      item.className = "kselect-item" + (opt.selected ? " selected" : "");
      item.dataset.value = opt.value;
      item.textContent = opt.textContent;
      item.addEventListener("click", (ev) => {
        ev.stopPropagation();
        sel.value = opt.value;
        btn.querySelector(".kselect-label").textContent = opt.textContent;
        menu.querySelectorAll(".kselect-item").forEach((x) => x.classList.toggle("selected", x === item));
        wrap.classList.remove("open", "up");
        sel.dispatchEvent(new Event("change", { bubbles: true }));
      });
      menu.appendChild(item);
    });
    btn.addEventListener("click", (ev) => {
      ev.stopPropagation();
      const willOpen = !wrap.classList.contains("open");
      closeAllSelects(wrap);
      if (willOpen) {
        const rect = btn.getBoundingClientRect();
        const flip = rect.bottom + 240 > window.innerHeight && rect.top > 240;
        wrap.classList.toggle("up", flip);
        wrap.classList.add("open");
      } else {
        wrap.classList.remove("open", "up");
      }
    });
    sel.addEventListener("change", () => {
      const o = sel.options[sel.selectedIndex];
      if (o) btn.querySelector(".kselect-label").textContent = o.textContent;
      menu.querySelectorAll(".kselect-item").forEach((x) => x.classList.toggle("selected", x.dataset.value === sel.value));
    });
    wrap.appendChild(btn);
    wrap.appendChild(menu);
  });
}
function show(title, body, buttons) {
  const m = $("modal");
  m.innerHTML = `<h2>${title}</h2>${body}<div class="fail" role="alert" id="errorBox"></div>${actions(
    ...buttons
  )}`;
  enhanceSelects(m);
  if (!m.open) m.showModal();
}
function close() {
  if ($("modal").open) $("modal").close();
  if (previousDraft !== null) {
    draft = previousDraft;
    previousDraft = null;
    render();
  }
  padRestore();
}
const back = () => button("close", cancel());
const consentTitle = () => L("Join the activity count");
const privacy = () =>
  L(
    "If you join, only while playing, a random session ID is sent to Cloudflare every 3 minutes. Sessions expire after 5 minutes of inactivity. If you decline, only the total is requested. Connections expose your IP to the infrastructure. Change your choice in Settings."
  );
let welcomeAt = 0;
function welcome() {
  if (!welcomeAt) welcomeAt = Date.now();
  const dialog = $("modal");
  dialog.innerHTML =
    '<div class="row between wrap"><strong class="welcome-brand">KYZE LAUNCHER</strong>' +
    flags() +
    "</div><h2>" +
    L("Important notice") +
    "</h2><p>" +
    loc14(
      "KYZE is a LARP-based fork designed for lower-end PCs. If you have a more powerful PC, we recommend trying other ports to compare performance."
    ) +
    '</p><section class="notice16"><strong>' +
    consentTitle() +
    (lang === "ar" ? "؟" : "?") +
    "</strong><p>" +
    privacy() +
    "</p>" +
    '</section><div id="wait" class="sub"></div><div id="errorBox" role="alert"></div>' +
    actions(
      button("decline", L("Do not participate")),
      button("accept", L("Participate"), "", "primary")
    );
  if (!dialog.open) dialog.showModal();
  countdown();
}
function countdown() {
  if (!$("wait")) return;
  const left = Math.max(0, Math.ceil(10 - (Date.now() - welcomeAt) / 1000));
  $("wait").textContent = left ? left + " s" : "";
  $("modal")
    .querySelectorAll(".actions button")
    .forEach((b) => (b.disabled = left > 0));
}
function status() {
  return H.playing
    ? L("Running")
    : H.busy
    ? L("Starting…")
    : ready()
    ? L("Ready to play")
    : L("Set up installation");
}
function ready() {
  return S.game && S.script && S.linked;
}
function frame(partial = true) {
  updateSidebar();
  document.documentElement.lang = lang === "ar" ? "ar" : "en-US";
  document.documentElement.dir = lang === "ar" ? "rtl" : "ltr";
  $("nav").innerHTML =
    nav
      .map(
        ([group, items]) =>
          `<div class="navgroup"><label>${t(navEN[group])}</label>${items
            .map(
              ([id]) => `<button class="navbtn ${
                page === id || (page === "privacy" && id === "settings")
                  ? "active"
                  : ""
              }" data-go="${id}">${ic(id === "github" ? "refresh" : id)}
  <span>${nameOf(id)}
  </span></button>`
            )
            .join("")}</div>`
      )
      .join("");
  $(
    "profileArea"
  ).innerHTML = `<button class="profile-button" data-act="profile">${avatar(
    profileName(),
    P.photo
  )}<div class="grow"><div class="who">${esc(
    profileName()
  )}</div><div class="sub">${L("Edit profile")}</div></div>${ic(
    "settings"
  )}</button><div class="profile-tools">${flags()}</div>`;
  const sa = $("sidebarActions");
  if (sa) {
    const quitLabel = lang === "ar" ? "إغلاق" : "Exit";
    sa.innerHTML =
      `<button class="side-icon-btn" type="button" data-act="openRepo" aria-label="GitHub">${githubMark}</button>` +
      `<button class="side-icon-btn" type="button" data-go="support" aria-label="${esc(nameOf("support"))}">${ic("support")}</button>` +
      `<button class="side-icon-btn" type="button" data-go="github" aria-label="${esc(nameOf("github"))}">${ic("refresh")}</button>` +
      `<button class="side-icon-btn side-quit" type="button" data-act="quitApp" aria-label="${esc(quitLabel)}"><svg viewBox="0 0 24 24" class="ic" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round" stroke-linejoin="round"><path d="M18.36 6.64a9 9 0 1 1-12.73 0"/><line x1="12" y1="2" x2="12" y2="12"/></svg></button>`;
  }
  buildHeader();
  if (partial) padRestore();
}
const hardwareSpecs = () => [
  [t("Processor"), esc(H.hw?.cpu || "—"), "chip", ""],
  [t("Graphics card"), esc(gpu().label || "—"), "gpu", ""],
  [t("RAM"), esc(H.hw?.ram || "—"), "ram", ""],
  [
    t("Page file"),
    esc(H.hw?.page || "—"),
    "pagefile",
    H.hw?.autoPage === "True" ? t("Automatic") : "",
  ],
];
function inputDevice() {
  return `<div class="hero-controller"><span class="controller-icon">${ic(
    device ? "controller" : "controls"
  )}</span><span class="grow">${esc(
    device || L("Keyboard & mouse")
  )}</span><span class="connection-state green"><span class="dot"></span>${L(
    "Connected"
  )}</span></div>`;
}
function home() {
  const launch = H.playing
    ? button("stop", "■ &nbsp; " + L("STOP"), "", "primary stop15")
    : H.busy
    ? '<button class="primary" disabled>' + status() + "</button>"
    : ready()
    ? button("play", t("PLAY"), "play", "primary")
    : button("files", L("SET UP"), "install", "primary");
  return `<section class="hero panel"><div class="hero-art"><img src="${ART}" alt=""></div><div class="hero-info"><div class="row">${badge(
    "KYZE " + esc(S.version),
    "ok"
  )}<span class="sub">Windows</span></div><h1>Grand Theft Auto VI</h1><div class="row ${
    ready() ? "green" : "alert"
  }"><span class="dot"></span>${status()}</div><div class="row launch">${launch}${
    ready() && !H.playing && !H.busy
      ? button(
          "prep-balanced",
          labelFor("Prepare shaders"),
          "compat",
          "prep-btn"
        )
      : ""
  }${button(
    "files",
    "",
    "settings",
    "iconbtn",
    labelFor("Open installation settings")
  )}</div><div class="row between"><span class="switch">${choice(
    "intro",
    P.intro,
    introLabel()
  )}<span class="sub">${introLabel()}</span></span><span class="sub" id="elapsed"></span></div><div id="inputDevice">${inputDevice()}</div></div></section><div class="cols2 home-overview">${panel(
    L("Hardware"),
    hardwareTiles(),
    "chip"
  )}${panel(t("Installation status"), checks(), "diagnostic")}</div>`;
}
function options(k, values, v, labels = values) {
  return `<select id="${k}">${values
    .map(
      (x, i) => `<option value="${esc(x)}" ${x === v ? "selected" : ""}
  >${esc(labels[i])}
  </option>`
    )
    .join("")}</select>`;
}
const values = () => ({
  ...gfx.values,
  frame_rate: gfx.options.frame_rate,
  stream_budget: gfx.options.stream_budget,
});
function diffs() {
  const v = values();
  return Object.entries(draft).filter(([k, x]) => x !== v[k]);
}
function frameRateNotice() {
  const desired = draft.desired_fps,
    launch = draft.frame_rate ?? gfx.options.frame_rate;
  if (!desired || !launch || String(desired) === String(launch)) return "";
  const label = L("The preset and launch script specify different values.");
  return (
    '<div class="fps-note">' +
    label +
    "<br>settings.ini · desired_fps = " +
    esc(desired) +
    "<br>options.ini · frame_rate = " +
    esc(launch) +
    "</div>"
  );
}
function review() {
  const d = diffs();
  if (!d.length) {
    notify(L("No changes."));
    return;
  }
  const v = values();
  show(
    L("Confirm changes"),
    "<p>" +
      L("Apply these settings?") +
      "</p>" +
      frameRateNotice() +
      (d.some(([key]) => key === "stream_budget")
        ? '<div class="notice">' + ic("info") + streamHint() + "</div>"
        : "") +
      sub(L("A .bak copy is saved beside each changed file.")) +
      "<pre>" +
      esc(d.map(([k, x]) => k + "   " + (v[k] ?? "—") + " → " + x).join("\n")) +
      "</pre>",
    [back(), button("write", saveText(), "check", "primary")]
  );
}
const gb = formatBytes;
function update() {
  if (H.attached) document.title = "KyzeLauncher";
  if (!$("online")) return;
  $("online").textContent = H.active < 0 ? "—" : H.active;
  $("online").title = H.active < 0 ? unavailable() : L("Recent game sessions");
  if ($("playerUnit")) $("playerUnit").textContent = playerUnit(H.active);
  $("warning").textContent = H.warning?.includes("invalid time")
    ? labelFor(
        "The playtime in preferences.txt is invalid. The original file was kept."
      )
    : H.warning || "";
  if ($("elapsed"))
    $("elapsed").textContent = H.seconds >= 1 ? "◷ " + label16(H.seconds) : "";
  if ($("ram1")) {
    $("ram1").textContent = gb(H.mem);
    $("ram2").textContent = gb(H.portMem);
  }
  updateDetails();
}
function render(reset = false) {
  frame(false);
  $("content").innerHTML = pageBody();
  enhanceSelects($("content"));
  if (reset) $("view").scrollTop = 0;
  update();
  padRestore();
}
async function navigate(k) {
  if (
    page === "sliders" &&
    gfx &&
    !gfx.missing &&
    diffs().length &&
    k !== page &&
    !(await dropChanges())
  )
    return;
  if (!(await beforePage(k))) return;
  if (k === "sliders" && page !== "sliders") {
    gfx = await api("read");
    draft = {};
  }
  if (k === "terminal") logs = await api("logs");
  if (k === "disk") storage = storage?.port === P.root ? storage : null;
  page = k;
  render(true);
  loadDetails(k);
}
function profileName() {
  return P.name || labelFor("Player");
}
function profile() {
  photo = P.photo;
  show(
    L("Edit profile"),
    `<div class="row"><div id="avatar">${avatar(
      profileName(),
      photo
    )}</div><input type="text" id="username" maxlength="36" value="${esc(
      profileName()
    )}"></div><div class="row"><input id="pic" hidden style="display:none" type="file" accept="image/png,image/jpeg,image/webp">${button(
      "choosePhoto",
      L("Choose picture"),
      "folder"
    )}${button("remove", L("Remove photo"))}</div>`,
    [back(), button("saveProfile", saveText(), "check", "primary")]
  );
}
async function setting(key, value = "", yes = false, game = "") {
  load(
    await api("setting", {
      key,
      value,
      yes,
      game,
    })
  );
  render();
  if (!P.accepted || ($("modal").open && $("wait") && key === "lang"))
    welcome();
}
async function click(b) {
  if (b.dataset.lang) {
    await setting("lang", b.dataset.lang);
    return;
  }
  if (await desktopClick(b)) return;
  if (await extraClick(b)) return;
  if (b.dataset.go) return navigate(b.dataset.go);
  if (b.dataset.field) {
    draft[b.dataset.field] = b.dataset.option;
    render();
    return;
  }
  const k = b.dataset.act;
  if (!k) return;
  if (k.startsWith("folder-"))
    return api("folder", {
      key: k.slice(7),
    });
  if (k.startsWith("tab-")) {
    tab = k.slice(4);
    render();
    return;
  }
  if (k.startsWith("gtx")) {
    if (gfx.missing) {
      notify("settings.ini • " + unavailable());
      return;
    }
    previousDraft = draft;
    draft = {
      ...(k === "gtx1650" ? gtx1650 : gtx),
    };
    if (!diffs().length) {
      close();
      notify(L("Preset already applied."));
      return;
    }
    render();
    review();
    return;
  }
  switch (k) {
    case "close":
      close();
      return;
    case "accept":
    case "decline":
      await setting("participate", "", k === "accept");
      close();
      return;
    case "intro":
      return setting("intro", "", !P.intro);
    case "presence":
      return setting("participate", "", !P.participate);
    case "profile":
      profile();
      return;
    case "remove":
      if (!(await ask(L("Remove profile photo?")))) return;
      photo = "";
      $("pic").value = "";
      $("avatar").innerHTML = avatar($("username").value, "");
      return;
    case "saveProfile":
      await setting("profile", $("username").value, false, photo);
      close();
      return;
    case "hide":
      return api("hide");
    case "refresh":
      if (page === "disk") {
        loadDetails("disk", true);
        return;
      }
      load(await api("refresh"));
      render();
      return;
    case "copy":
      await navigator.clipboard.writeText($("report").value);
      notify(L("Copied"));
      return;
    case "paths":
      show(
        "game-dir.txt",
        "<p>" +
          L(
            "Save paths and link this game folder? The previous link will be backed up if changed."
          ) +
          "</p><pre>" +
          esc($("path-port").value + "\n" + $("path-game").value) +
          "</pre>",
        [back(), button("savePaths", saveText(), "check", "primary")]
      );
      return;
    case "savePaths":
      load(
        await api("paths", {
          value: $("path-port").value,
          game: $("path-game").value,
          yes: true,
        })
      );
      close();
      render();
      dirDraft = null;
      drive = "";
      if (ready()) await navigate("home");
      return;
    case "play":
      show(
        nameOf("home"),
        "<p>" +
          L("Run scripts from trusted installations only.") +
          "</p><pre>" +
          esc(P.root + "\\kyze.cmd" + (P.intro ? " -Intro" : "")) +
          "</pre>" +
          (P.minimize === "ask"
            ? "<p>" + L("Minimize to tray when playing?") + "</p>"
            : ""),
        P.minimize === "ask"
          ? [
              back(),
              button("start", L("No")),
              button("startMin", L("Yes"), "play", "primary"),
            ]
          : [
              back(),
              button(
                P.minimize === "yes" ? "startMin" : "start",
                nameOf("home"),
                "play",
                "primary"
              ),
            ]
      );
      return;
    case "start":
    case "startMin":
      load(
        await api("start", {
          yes: k === "startMin",
        })
      );
      close();
      render();
      return;
    case "stop":
      show(
        "KYZE",
        "<p>" +
          L("Force quit kyze.exe? Unsaved progress will be lost.") +
          "</p>",
        [back(), button("kill", L("Stop"), "", "stop15")]
      );
      return;
    case "kill":
      load(await api("stop"));
      close();
      render();
      return;
    case "custom": {
      const w = Number($("cw").value),
        h = Number($("ch").value);
      if (![w, h].every((x) => Number.isInteger(x) && x >= 320 && x <= 16384))
        throw Error("320 – 16384 px");
      delete custom[portKey];
      draft.resolution = w + "x" + h;
      render();
      return;
    }
    case "reset":
      if (diffs().length && !(await dropChanges())) return;
      gfx = await api("read");
      draft = {};
      render();
      return;
    case "apply":
      review();
      return;
    case "write":
      gfx = await api("write", {
        changes: Object.fromEntries(diffs()),
        revision: gfx.revision,
        yes: true,
      });
      draft = {};
      previousDraft = null;
      close();
      render();
      notify(L("Settings saved."));
      return;
  }
}
async function onChange(n) {
  if (await desktopChange(n)) return;
  if (await extraChange(n)) return;
  if (n.id === "minimize") return setting("minimize", n.value);
  if (n.id === "diskChoice") {
    drive = n.value;
    render();
  }
  if (n.id.startsWith("opt-") && n.value !== "—") {
    draft[n.id.slice(4)] = n.value;
    render();
  }
  if (n.id === "pic" && n.files.length) {
    const f = n.files[0];
    if (!/^image\/(png|jpeg|webp)$/.test(f.type) || f.size > 10000000)
      throw Error("PNG / JPG / WebP · 10 MB");
    const img = await createImageBitmap(f),
      canvas = document.createElement("canvas"),
      sz = Math.min(img.width, img.height);
    canvas.width = canvas.height = 240;
    canvas
      .getContext("2d")
      .drawImage(
        img,
        (img.width - sz) / 2,
        (img.height - sz) / 2,
        sz,
        sz,
        0,
        0,
        240,
        240
      );
    img.close();
    photo = canvas.toDataURL("image/jpeg", 0.89);
    $("avatar").innerHTML = avatar($("username").value, photo);
  }
}
async function pendingConfirmation(button, perform) {
  const modal = $("modal");
  if (
    !modal.open ||
    !["write", "proceed", "savePaths", "saveProfile"].includes(
      button.dataset.act
    )
  )
    return perform();
  const buttons = Array.from(modal.querySelectorAll("button"));
  const disabled = buttons.map((b) => b.disabled),
    old = button.innerHTML;
  const message =
    button.dataset.act === "write" ||
    button.dataset.act === "savePaths" ||
    button.dataset.act === "saveProfile"
      ? L("Applying…")
      : L("Working…");
  const error = $("errorBox");
  if (error) {
    error.classList.remove("visible");
    error.textContent = "";
  }
  buttons.forEach((b) => (b.disabled = true));
  modal.setAttribute("aria-busy", "true");
  button.setAttribute("aria-busy", "true");
  button.innerHTML =
    '<span class="confirm-spinner" aria-hidden="true"></span><span role="status">' +
    message +
    "</span>";
  try {
    if (typeof requestAnimationFrame === "function" && !document.hidden)
      await new Promise((resolve) => {
        requestAnimationFrame(() => requestAnimationFrame(resolve));
        setTimeout(resolve, 85);
      });
    return await perform();
  } finally {
    button.innerHTML = old;
    button.removeAttribute("aria-busy");
    modal.removeAttribute("aria-busy");
    buttons.forEach((b, i) => (b.disabled = disabled[i]));
  }
}
async function guard(fn) {
  if (busy) return;
  busy = true;
  try {
    await fn();
  } catch (e) {
    notify(errorText(e));
  } finally {
    busy = false;
    padRestore();
  }
}
document.addEventListener("click", (e) => {
  const b = e.target.closest("button");
  if (b && !b.disabled) guard(() => pendingConfirmation(b, () => click(b)));
});
document.addEventListener("change", (e) => guard(() => onChange(e.target)));
$("modal").addEventListener("cancel", (e) => {
  e.preventDefault();
  if (P.accepted && !busy) close();
});
function checkDevice() {
  const pad = Array.from(navigator.getGamepads?.() || []).find(
    (p) => p?.connected
  );
  const id = pad?.id || "";
  const model = padName(id);
  if (model !== device) {
    device = model;
    if ($("inputDevice")) $("inputDevice").innerHTML = inputDevice();
    const label = document.querySelector?.("#padInfo");
    if (label) label.textContent = device || msg("padDetect");
  }
}
// Standard-layout gamepads only. Require a fresh press after focus or game changes.
function padName(id = "") {
  if (!id) return "";
  if (/0df2|DualSense Edge/i.test(id)) return "DualSense Edge";
  if (/0ce6|DualSense/i.test(id)) return "DualSense";
  if (/05c4|09cc|DualShock 4/i.test(id)) return "DualShock 4";
  if (/Xbox\s*360/i.test(id)) return "Xbox 360";
  if (/Xbox\s*Series/i.test(id)) return "Xbox Series";
  if (/Xbox\s*One/i.test(id)) return "Xbox One";
  return /XInput/i.test(id) ? "Xbox / XInput" : id.split(" (")[0];
}
function padCommand(pad) {
  if (!pad || pad.mapping !== "standard") return "";
  const pressed = (i) => pad.buttons[i]?.pressed;
  if (pressed(1)) return "back";
  if (pressed(0)) return "ok";
  const [x = 0, y = 0] = pad.axes || [];
  if (pressed(12) || y < -0.7) return "up";
  if (pressed(13) || y > 0.7) return "down";
  if (pressed(14) || x < -0.7) return "left";
  if (pressed(15) || x > 0.7) return "right";
  return "";
}
// Navigation stays within the current region. Never use DOM order to pick
// a default for the whole window (the first element is the fold button).
const padSelector =
  "button:not(:disabled),a[href],summary,select:not(:disabled),input:not(:disabled):not([type=hidden]),textarea:not(:disabled)";
let padMode = false,
  padMark = null;
function padClear() {
  padMode = false;
  padMark = null;
  document.body?.classList.remove("controller");
}
document.addEventListener("pointerdown", padClear, true);
document.addEventListener("keydown", padClear, true);
function padVisible(el) {
  return (
    el &&
    el.getClientRects().length > 0 &&
    getComputedStyle(el).visibility === "visible" &&
    !el.closest("[inert]") &&
    !el.disabled
  );
}
function padItems(area) {
  return [...area.querySelectorAll(padSelector)].filter(padVisible);
}
function padZone(el) {
  return el?.closest?.("#nav,#profileArea,.brand,.top,#content") || null;
}
function padToken(el) {
  return JSON.stringify([
    el.tagName,
    el.id,
    el.getAttribute("href"),
    Object.entries(el.dataset).filter(([k]) => k !== "last"),
  ]);
}
function padRemember(el) {
  if (!padMode) return;
  const zone = padZone(el);
  if (!zone) return;
  const key = padToken(el);
  padMark = {
    zone,
    key,
    page,
    ordinal: [...zone.querySelectorAll(padSelector)]
      .filter((n) => padToken(n) === key)
      .indexOf(el),
  };
}
document.addEventListener("focusin", (e) => padRemember(e.target));
function padFocus(el, scroll = true) {
  if (!padVisible(el)) return;
  el.focus({
    preventScroll: true,
  });
  if (scroll)
    el.scrollIntoView({
      block: "nearest",
      inline: "nearest",
      behavior: "instant",
    });
}
function padSide() {
  return (
    document.querySelector("#nav .navbtn.active") ||
    document.querySelector("#nav .navbtn")
  );
}
function padPrimary() {
  const content = $("content");
  const primary =
    page === "home" ? content.querySelector(".launch .primary") : null;
  return padVisible(primary) ? primary : padItems(content)[0] || padSide();
}
function padDialog() {
  return [...document.querySelectorAll("dialog[open]")].at(-1);
}
function padRestore() {
  if (
    !padMode ||
    !document.body ||
    padDialog() ||
    H.busy ||
    H.playing ||
    closing ||
    !document.hasFocus()
  )
    return;
  if (padZone(document.activeElement) && padVisible(document.activeElement))
    return;
  const m = padMark;
  if (m && m.page === page && m.zone.isConnected) {
    const same = [...m.zone.querySelectorAll(padSelector)].filter(
      (n) => padToken(n) === m.key
    )[m.ordinal];
    if (padVisible(same)) {
      padFocus(same);
      return;
    }
  }
  padFocus(m?.zone === $("nav") ? padSide() : padPrimary());
}
async function padEnter(el) {
  const k = el.dataset.go;
  padHeld = null;
  // Release the direction before moving inside the page.
  if (k !== page) await navigate(k);
  if (padMode && page === k && !padDialog() && document.hasFocus())
    padFocus(padPrimary());
}
function padTarget(current, nodes, key) {
  if (!nodes.includes(current)) return null;
  const horizontal = key === "left" || key === "right",
    sign = key === "up" || key === "left" ? -1 : 1;
  const axes = (el) => {
    const r = el.getBoundingClientRect();
    return horizontal
      ? [r.x, r.width, r.y, r.height]
      : [r.y, r.height, r.x, r.width];
  };
  const [x, w, y, h] = axes(current);
  let target = null,
    best = Infinity;
  for (const n of nodes) {
    if (n === current) continue;
    const [a, b, c, d] = axes(n);
    const ahead = (a + b / 2 - x - w / 2) * sign;
    if (ahead < 3) continue;
    const lateral = Math.max(0, y - (c + d), c - (y + h));
    if (horizontal && lateral > 4) continue;
    const distance = Math.max(0, sign > 0 ? a - x - w : x - a - b);
    const score =
      distance +
      lateral * 2.5 +
      Math.abs(c + d / 2 - y - h / 2) * 0.15 +
      ahead * 0.03;
    if (score < best) {
      best = score;
      target = n;
    }
  }
  return target;
}
function padSidebar(current, key) {
  const side = document.querySelector(".sidebar"),
    nav = padItems($("nav"));
  const fold = $("fold"),
    profile = side.querySelector(".profile-button");
  const index = nav.indexOf(current);
  if (current === fold) {
    if (key === "down" || key === "right") padFocus(padSide());
    return;
  }
  if (index >= 0) {
    if (key === "right") {
      if (current.dataset.go) guard(() => padEnter(current));
      else padFocus(padPrimary());
    } else if (key === "down") padFocus(nav[index + 1] || profile);
    else if (key === "up") padFocus(nav[index - 1] || fold);
    return;
  }
  const flags = padItems($("profileArea")).filter((el) => el.dataset.lang);
  if (current === profile) {
    if (key === "up") padFocus(nav.at(-1));
    if (key === "down")
      padFocus(flags.find((el) => el.dataset.lang === lang) || flags[0]);
    if (key === "right") padFocus(padPrimary());
  } else if (key === "up") padFocus(profile);
  else padFocus(padTarget(current, flags, key));
}
function padMove(current, key, dialog, items) {
  if (dialog) {
    padFocus(padTarget(current, items, key));
    return;
  }
  if (current.closest(".sidebar")) {
    padSidebar(current, key);
    return;
  }
  const inTop = current.closest(".top");
  if (inTop && key === "down") {
    padFocus(padPrimary());
    return;
  }
  const group = inTop || $("content");
  const next = padTarget(
    current,
    items.filter((n) => group.contains(n)),
    key
  );
  if (next) padFocus(next);
  else if (key === "left") padFocus(padSide());
  else if (key === "up" && !inTop)
    padFocus(document.querySelector(".top .version-button"));
}
let padHeld = null,
  padClock = 0,
  padId = "";
function padStep() {
  if (
    !S ||
    !document.hasFocus() ||
    document.hidden ||
    H.busy ||
    H.playing ||
    closing
  ) {
    padHeld = null;
    return;
  }
  const pad = Array.from(navigator.getGamepads?.() || []).find(
    (p) => p?.connected && p.mapping === "standard"
  );
  if (!pad) {
    padHeld = null;
    if (padMode) padClear();
    return;
  }
  const id = pad.index + " " + pad.id;
  if (id !== padId) {
    padHeld = null;
    padId = id;
  }
  const key = padCommand(pad),
    now = Date.now();
  if (!key) {
    padHeld = "";
    return;
  }
  if (padHeld === null) return;
  const repeating = padHeld === key;
  if (repeating && (key === "ok" || key === "back" || now < padClock)) return;
  padHeld = key;
  padClock = now + (repeating ? 155 : 420);
  const dialog = padDialog();
  if (busy && !dialog?.classList.contains("ask3")) return;
  if (captureKey) {
    if (key === "back") closeCapture();
    return;
  }
  padMode = true;
  document.body?.classList.add("controller");
  let current = document.activeElement;
  if (!dialog && padMark && !padZone(current)) {
    padRestore();
    current = document.activeElement;
    if (key === "ok") return;
  }
  if (key === "back") {
    if (dialog)
      dialog.dispatchEvent(
        new Event("cancel", {
          cancelable: true,
        })
      );
    else if (!current?.closest?.("#nav .navbtn") || current !== padSide())
      padFocus(padSide());
    else if (P.accepted && page !== "home")
      guard(async () => {
        await navigate("home");
        if (padMode) padFocus(padSide());
      });
    return;
  }
  const items = padItems(dialog || document);
  if (!items.length) return;
  if (!items.includes(current)) {
    if (dialog) padFocus(items[0]);
    else if (key === "right" || key === "ok") padFocus(padPrimary());
    else {
      const side = padSide();
      padFocus(side);
      if (key === "down" && side) padSidebar(side, key);
    }
    return;
  }
  padRemember(current);
  if (key === "ok") {
    if (!dialog && current.closest("#nav") && current.dataset.go)
      guard(() => padEnter(current));
    else if (current.tagName !== "SELECT") current.click();
    return;
  }
  if (current.tagName === "SELECT" && (key === "left" || key === "right")) {
    const idx = current.selectedIndex + (key === "left" ? -1 : 1);
    if (current.options[idx] && !current.options[idx].disabled) {
      current.selectedIndex = idx;
      current.dispatchEvent(
        new Event("change", {
          bubbles: true,
        })
      );
    }
    return;
  }
  padMove(current, key, dialog, items);
}
if (navigator.getGamepads && typeof document.hasFocus === "function")
  setInterval(padStep, 50);
let failures = 0;
function fmtClock(sec) {
  const s = Math.max(0, Math.round(sec || 0));
  const m = Math.floor(s / 60);
  const r = s % 60;
  return m + ":" + (r < 10 ? "0" : "") + r;
}
function renderPrepDock(p) {
  let el = document.getElementById("prepDock");
  if (!p || p.status === "idle") {
    if (el) el.classList.remove("show");
    return;
  }
  if (!el) {
    el = document.createElement("div");
    el.id = "prepDock";
    document.body.appendChild(el);
  }
  el.classList.add("show");
  const running = p.status === "running";
  const scanning = running && p.phase === "scanning" && !(p.total > 0);
  const pct = p.total > 0 ? Math.min(100, Math.round((p.done * 100) / p.total)) : -1;
  const stLabel =
    p.status === "running"
      ? scanning
        ? labelFor("Scanning game shaders")
        : labelFor("Preparing shaders")
      : p.status === "done"
      ? labelFor("Shader preparation complete")
      : p.status === "cancelled"
      ? labelFor("Cancelled")
      : labelFor("Shader preparation failed");
  const metaParts = [];
  if (p.mode) metaParts.push(p.mode.toUpperCase());
  if (scanning && p.done > 0) metaParts.push(p.done + " " + labelFor("shaders"));
  if (!scanning && pct >= 0) metaParts.push(pct + "%");
  if (!scanning && p.total > 0) metaParts.push(p.done + " / " + p.total);
  if (running && p.eta >= 0) metaParts.push(labelFor("Remaining") + " " + fmtClock(p.eta));
  if (p.elapsed > 0) metaParts.push(labelFor("Elapsed") + " " + fmtClock(p.elapsed));
  const barCls =
    p.status === "done"
      ? "prep-bar done"
      : p.status === "failed" || p.status === "cancelled"
      ? "prep-bar failed"
      : pct >= 0
      ? "prep-bar"
      : "prep-bar indet";
  const barStyle = pct >= 0 ? `style="width:${pct}%"` : "";
  const actBtn = running
    ? button("cancelPrepare", labelFor("Cancel"), "", "ghost")
    : button("dismissPrepare", labelFor("Close"), "", "ghost");
  el.innerHTML =
    `<div class="prep-head"><div class="prep-title">${esc(stLabel)}</div><div class="prep-meta"><span>${esc(metaParts.join(" · "))}</span>${actBtn}</div></div>` +
    `<div class="prep-track"><div class="${barCls}" ${barStyle}></div></div>` +
    `<div class="prep-line">${esc(p.line || "")}</div>`;
}
async function poll() {
  countdown();
  checkDevice();
  if (polling || busy || !S || closing) return;
  polling = true;
  try {
    const h = await api("pulse");
    if (busy) return;
    const changed = H.busy !== h.busy || H.playing !== h.playing,
      hardware = JSON.stringify(H.hw) !== JSON.stringify(h.hw);
    const released = JSON.stringify(H.release) !== JSON.stringify(h.release);
    H = h;
    failures = 0;
    renderPrepDock(h.prep);
    if (released) {
      checkingNow = false;
      if (["home", "github"].includes(page)) render();
      else frame();
    }
    if (
      changed ||
      (hardware && ["home", "diagnostic", "settings"].includes(page))
    ) {
      if (["home", "diagnostic", "settings"].includes(page)) render();
      else frame();
      if (changed && h.notice === "FAILED")
        notify(L("Startup failed. Check logs."));
    }
    if (page === "terminal" || (page === "home" && P.showLogs && H.busy))
      logs = await api("logs");
    update();
  } catch (e) {
    if (++failures >= 3) {
      $("content").textContent = L("Session ended. Reopen KyzeLauncher.");
      closing = true;
      close();
      window.close();
    }
  } finally {
    polling = false;
  }
}
async function init() {
  try {
    load(await api("state"));
    render();
    if (!P.accepted) welcome();
    setInterval(poll, 1000);
  } catch (e) {
    $("content").textContent = "KyzeLauncher • " + errorText(e);
  }
}
init();
