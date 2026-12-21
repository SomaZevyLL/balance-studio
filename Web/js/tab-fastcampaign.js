// Fast Campaign has its own config. A refresh may update the live badge without replacing a draft.
let fastCampaignLoaded = false;
let fastCampaignState = null;
const fastCampaignRequest = latestRequest();
const fastCampaignLabels = {
  ru: {
    fcSub: 'Опыт за убийства умножается только в кампании, с учётом её общего бонуса. Бонус скорости действует во всех зонах.',
    fcRefresh: 'Обновить статус', fcSave: 'Сохранить и применить', fcToggle: 'Включить ускорение',
    fcXpLabel: 'Опыт за убийства (×)', fcXpHint: 'От 1 до 100. По умолчанию ×5. Действует в актах 1–10 (с учётом штрафа за разницу уровней).',
    fcSpeedLabel: 'Скорость передвижения (+%)', fcSpeedHint: 'От 0 до 300. Применяется сразу в текущей зоне и во всех локациях; 0 снимает бонус.',
    fcConflict: 'Активен оригинальный fastcampaign. Ускорение Balance Studio приостановлено, чтобы опыт и скорость не удваивались. Сохранённые значения вступят в силу после отключения оригинала.',
    fcChatTitle: 'Команды в игре', fcChatStatus: 'Проверить статус, включить или выключить ускорение.',
    fcChatXp: 'Установить множитель опыта за убийство.', fcChatSpeed: 'Установить бонус скорости в процентах.',
    fcChatHint: 'Команды сохраняют настройки на сервере. Они подчиняются правилам доступа Balance Studio.',
    on: 'Ускорение активно', off: 'Ускорение выключено', blocked: 'Приостановлено',
    preview: (xp, speed) => `После применения · опыт ×${xp} · скорость +${speed}%`,
    saved: 'Настройки ускорения сохранены.', draft: 'Сервер изменился. Ваш черновик сохранён в форме.'
  },
  en: {
    fcSub: 'The kill XP multiplier applies only in campaign areas and stacks with the campaign XP bonus. Movement speed applies in all areas.',
    fcRefresh: 'Refresh status', fcSave: 'Save & Apply', fcToggle: 'Enable Fast Campaign',
    fcXpLabel: 'Kill experience (×)', fcXpHint: '1 to 100. Default ×5. Applies in Acts 1–10 (after PoE level-difference penalty).',
    fcSpeedLabel: 'Movement speed (+%)', fcSpeedHint: '0 to 300. Applies immediately in the current zone and all areas; 0 removes the bonus.',
    fcConflict: 'The original fastcampaign mod is active. Balance Studio pauses its bonuses to avoid stacking XP and speed twice. Saved settings take effect when the original mod is disabled.',
    fcChatTitle: 'In-game commands', fcChatStatus: 'Show status or turn Fast Campaign on or off.',
    fcChatXp: 'Set the kill XP multiplier.', fcChatSpeed: 'Set the movement speed bonus as a percentage.',
    fcChatHint: 'Commands save settings on the server and follow Balance Studio access rules.',
    on: 'Active', off: 'Disabled', blocked: 'Paused',
    preview: (xp, speed) => `After applying · XP ×${xp} · speed +${speed}%`,
    saved: 'Fast Campaign settings saved.', draft: 'Server settings changed. Your draft is still in the form.'
  }
};

const FC_DEFAULTS = { enabled: false, experience: 5, speed: 50 };

function readFastCampaign() {
  return { enabled: $('fcEnabled').checked, experience: $('fcXp').valueAsNumber, speed: $('fcSpeed').valueAsNumber };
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
  if (replace || !studioNav.dirty('fastcampaign')) {
    const cfg = result.data.config;
    $('fcEnabled').checked = cfg.enabled;
    $('fcXp').value = cfg.experience;
    $('fcSpeed').value = cfg.speed;
    studioNav.baseline('fastcampaign');
  } else if (JSON.stringify(prev?.config) !== JSON.stringify(result.data.config)) {
    toast(fastCampaignLabels[lang].draft);
  }
  fastCampaignLoaded = true;
  $('fcSave').disabled = false;
  renderFastCampaign();
}

async function saveFastCampaign() {
  const root = $('panelFastCampaign');
  if (!fastCampaignLoaded || root.inert || !validNumbers([$('fcXp'), $('fcSpeed')])) return;
  fastCampaignRequest.cancel();
  root.inert = true;
  try {
    const r = await apiRequest('/api/fastcampaign/save', {
      method: 'POST', headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify(readFastCampaign())
    });
    if (!r.ok) return;
    fastCampaignState = r.data;
    studioNav.baseline('fastcampaign');
    renderFastCampaign();
    toast(fastCampaignLabels[lang].saved);
  } finally { root.inert = false; }
}

function wireFastCampaignEvents() {
  $('panelFastCampaign').addEventListener('input', renderFastCampaign);
  $('panelFastCampaign').addEventListener('change', renderFastCampaign);
  $('fcRefresh').onclick = () => loadFastCampaign();
  $('fcSave').onclick = saveFastCampaign;
  studioNav.register('fastcampaign', {
    save: saveFastCampaign,
    discard: () => loadFastCampaign(true)
  });
}
