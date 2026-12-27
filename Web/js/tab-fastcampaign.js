// Fast Campaign has its own config. A refresh may update the live badge without replacing a draft.
let fastCampaignLoaded = false;
let fastCampaignState = null;
let fastCampaignSaved = null;
const fastCampaignRequest = latestRequest();
const fastCampaignLabels = {
  ru: {
    fcSub: 'Опыт за убийства и скорость повышаются только в боевых локациях актов 1–10. В городах, убежищах, эпилоге и на картах оба бонуса автоматически снимаются.',
    fcRefresh: 'Обновить статус', fcSave: 'Сохранить и применить', fcToggle: 'Включить ускорение',
    fcXpLabel: 'Опыт за убийства (×)', fcXpHint: 'От 1 до 100. По умолчанию ×5. Действует в актах 1–10 (с учётом штрафа за разницу уровней).',
    fcSpeedLabel: 'Скорость передвижения (+%)', fcSpeedHint: 'До 300%. Только в боевых локациях актов 1–10. При выходе бонус снимается автоматически. 0 отключает бонус.',
    fcConflict: 'Активен оригинальный fastcampaign. Ускорение Balance Studio приостановлено, чтобы опыт и скорость не удваивались. Сохранённые значения вступят в силу после отключения оригинала.',
    fcChatTitle: 'Команды в игре', fcChatStatus: 'Проверить статус, включить или выключить ускорение.',
    fcChatXp: 'Установить множитель опыта за убийство.', fcChatSpeed: 'Установить бонус скорости в процентах.',
    fcChatHint: 'Команды сохраняют настройки на сервере. Они подчиняются правилам доступа Balance Studio.',
    on: 'Ускорение включено', off: 'Ускорение выключено', blocked: 'Приостановлено',
    preview: (xp, speed) => `После применения в боевых зонах актов 1–10 · опыт ×${xp} · скорость +${speed}%`,
    saved: 'Настройки ускорения сохранены.', draft: 'Сервер изменился. Ваш черновик сохранён в форме.'
  },
  en: {
    fcSub: 'Kill XP and movement speed increase only in combat areas of Acts 1–10. Both bonuses turn off automatically in towns, hideouts, the epilogue and maps.',
    fcRefresh: 'Refresh status', fcSave: 'Save & Apply', fcToggle: 'Enable Fast Campaign',
    fcXpLabel: 'Kill experience (×)', fcXpHint: '1 to 100. Default ×5. Applies in Acts 1–10 (after PoE level-difference penalty).',
    fcSpeedLabel: 'Movement speed (+%)', fcSpeedHint: 'Up to 300%. Only in combat areas of Acts 1–10. The bonus ends automatically when you leave. Set to 0 to disable it.',
    fcConflict: 'The original fastcampaign mod is active. Balance Studio pauses its bonuses to avoid stacking XP and speed twice. Saved settings take effect when the original mod is disabled.',
    fcChatTitle: 'In-game commands', fcChatStatus: 'Show status or turn Fast Campaign on or off.',
    fcChatXp: 'Set the kill XP multiplier.', fcChatSpeed: 'Set the movement speed bonus as a percentage.',
    fcChatHint: 'Commands save settings on the server and follow Balance Studio access rules.',
    on: 'Enabled', off: 'Disabled', blocked: 'Paused',
    preview: (xp, speed) => `After applying in Acts 1–10 combat areas · XP ×${xp} · speed +${speed}%`,
    saved: 'Fast Campaign settings saved.', draft: 'Server settings changed. Your draft is still in the form.'
  }
};

const FC_DEFAULTS = { enabled: false, experience: 5, speed: 50 };

function readFastCampaign() {
  return { enabled: $('fcEnabled').checked, experience: $('fcXp').valueAsNumber, speed: $('fcSpeed').valueAsNumber };
}

function isFastCampaignDirty() {
  return fastCampaignLoaded && fastCampaignSaved
    && JSON.stringify(readFastCampaign()) !== JSON.stringify(fastCampaignSaved);
}

function discardFastCampaign() {
  if (!fastCampaignSaved) return;
  $('fcEnabled').checked = !!fastCampaignSaved.enabled;
  $('fcXp').value = fastCampaignSaved.experience;
  $('fcSpeed').value = fastCampaignSaved.speed;
  renderFastCampaign();
  if (typeof studioNav?.patchBaseline === 'function') studioNav.patchBaseline('campaign', { fastCampaign: fastCampaignSaved });
}

function renderFastCampaign() {
  const t = fastCampaignLabels[lang], cfg = fastCampaignState?.config;
  const conflict = !!fastCampaignState?.originalActive;
  const status = $('fcStatus');
  status.textContent = !cfg ? '…' : !cfg.enabled ? t.off : conflict ? t.blocked : t.on + ' · ×' + cfg.experience + ' / +' + cfg.speed + '%';
  status.classList.toggle('ok', !!cfg?.enabled && !conflict);
  $('fcConflict').classList.toggle('hidden', !conflict);
  const form = readFastCampaign();
  const active = form.enabled && !conflict;
  $('fcPreview').textContent = !validNumbers([$('fcXp'), $('fcSpeed')], false)
    ? apiErrorMessage(400, {code: 'fast_range'}) : t.preview(active ? form.experience : 1, active ? form.speed : 0);
  const xpMod = Number.isFinite(form.experience) && form.experience !== FC_DEFAULTS.experience;
  const speedMod = Number.isFinite(form.speed) && form.speed !== FC_DEFAULTS.speed;
  const fcMod = Boolean(form.enabled !== FC_DEFAULTS.enabled || xpMod || speedMod);
  $('fcEnabled').closest('.card')?.classList.toggle('is-modified', fcMod);
  $('fcXp').closest('.field')?.classList.toggle('is-modified', xpMod);
  $('fcSpeed').closest('.field')?.classList.toggle('is-modified', speedMod);
  if (typeof updateCampaignXpCombo === 'function') updateCampaignXpCombo();
}

function applyLangFastCampaign() {
  $('fcTitle').textContent = T().tabFastCampaign;
  for (const [id, text] of Object.entries(fastCampaignLabels[lang]))
    if (id.startsWith('fc')) $(id).textContent = text;
  renderFastCampaign();
}

async function loadFastCampaign(replace = false) {
  if ($('panelFastCampaign').inert) return;
  const current = fastCampaignRequest.begin();
  const result = await apiRequest('/api/fastcampaign/config', { cache: 'no-store' }, current);
  if (!current() || !result.ok) return;
  const prev = fastCampaignState;
  fastCampaignState = result.data;
  if (replace || !isFastCampaignDirty()) {
    const cfg = result.data.config;
    $('fcEnabled').checked = cfg.enabled;
    $('fcXp').value = cfg.experience;
    $('fcSpeed').value = cfg.speed;
    fastCampaignSaved = readFastCampaign();
    if (typeof studioNav?.patchBaseline === 'function') studioNav.patchBaseline('campaign', { fastCampaign: fastCampaignSaved });
  } else if (JSON.stringify(prev?.config) !== JSON.stringify(result.data.config)) {
    toast(fastCampaignLabels[lang].draft);
  }
  fastCampaignLoaded = true;
  $('fcSave').disabled = false;
  renderFastCampaign();
}

async function saveFastCampaign(opts = null) {
  const root = $('panelFastCampaign');
  if (!fastCampaignLoaded || root.inert || !validNumbers([$('fcXp'), $('fcSpeed')])) return false;
  fastCampaignRequest.cancel();
  root.inert = true;
  try {
    const headers = { 'Content-Type': 'application/json' };
    if (opts?.skipRevision) headers['X-BS-Skip-Revision'] = '1';
    const r = await apiRequest('/api/fastcampaign/save', {
      method: 'POST', headers,
      body: JSON.stringify(readFastCampaign())
    });
    if (!r.ok) return false;
    fastCampaignState = r.data;
    fastCampaignSaved = readFastCampaign();
    if (typeof studioNav?.patchBaseline === 'function') studioNav.patchBaseline('campaign', { fastCampaign: fastCampaignSaved });
    renderFastCampaign();
    if (!opts?.silentToast) toast(fastCampaignLabels[lang].saved);
    return true;
  } finally { root.inert = false; }
}

function wireFastCampaignEvents() {
  $('panelFastCampaign').addEventListener('input', renderFastCampaign);
  $('panelFastCampaign').addEventListener('change', renderFastCampaign);
  $('fcRefresh').onclick = () => loadFastCampaign();
  $('fcSave').onclick = () => saveFastCampaign();
}
