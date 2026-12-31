// The browser side of Klyroo.Guides: finds the target of a step, cuts it out of the mask, places the card beside it, keeps the keyboard in
// the guide, goes into the modal dialog that holds the target, puts the beacons on theirs, and keeps the progress in the local storage. The markup belongs
// to KlyGuideProvider and KlyGuideBeacons; this module only moves it.

const MARGIN = 8;
const GAP = 12;
const PADDING = 6;
// How long the page stays dark between two steps while the next one is prepared: less than what looks like a flash.
const GRACE = 200;
const FOCUSABLE =
  'button:not([disabled]), [href], input:not([disabled]):not([type="hidden"]), select:not([disabled]), textarea:not([disabled]), [tabindex]:not([tabindex="-1"])';

const clamp = (value, min, max) => Math.max(min, Math.min(value, Math.max(min, max)));

/**
 * Where a card goes beside a target. Tries the preferred side, the opposite one, then the two others, and keeps the side with the most room when
 * the card fits nowhere. The card always stays inside the viewport. Rectangles are { x, y, width, height }, sizes { width, height }.
 */
export function place(target, card, viewport, placement = 'bottom', rtl = false) {
  const preferred = placement === 'start' ? (rtl ? 'right' : 'left') : placement === 'end' ? (rtl ? 'left' : 'right') : placement;
  const opposite = { top: 'bottom', bottom: 'top', left: 'right', right: 'left' };
  const others = preferred === 'top' || preferred === 'bottom' ? ['right', 'left'] : ['bottom', 'top'];
  const room = {
    top: target.y - GAP - MARGIN - card.height,
    bottom: viewport.height - (target.y + target.height) - GAP - MARGIN - card.height,
    left: target.x - GAP - MARGIN - card.width,
    right: viewport.width - (target.x + target.width) - GAP - MARGIN - card.width,
  };
  const sides = [preferred, opposite[preferred], ...others];
  const side = sides.find((s) => room[s] >= 0) ?? sides.reduce((best, s) => (room[s] > room[best] ? s : best));
  const vertical = side === 'top' || side === 'bottom';
  const x = vertical ? target.x + target.width / 2 - card.width / 2 : side === 'left' ? target.x - GAP - card.width : target.x + target.width + GAP;
  const y = vertical ? (side === 'top' ? target.y - GAP - card.height : target.y + target.height + GAP) : target.y + target.height / 2 - card.height / 2;
  return {
    side,
    x: Math.round(clamp(x, MARGIN, viewport.width - card.width - MARGIN)),
    y: Math.round(clamp(y, MARGIN, viewport.height - card.height - MARGIN)),
  };
}

/** The path of the mask: the whole viewport minus a rounded hole. A clip path also lets the pointer through the hole. */
export function maskPath(viewport, hole, radius = 8) {
  const outer = `M0 0H${viewport.width}V${viewport.height}H0Z`;
  if (!hole) return outer;
  const { x, y, width: w, height: h } = hole;
  const r = Math.min(radius, w / 2, h / 2);
  return `${outer}M${x + r} ${y}H${x + w - r}A${r} ${r} 0 0 1 ${x + w} ${y + r}V${y + h - r}A${r} ${r} 0 0 1 ${x + w - r} ${y + h}H${x + r}A${r} ${r} 0 0 1 ${x} ${y + h - r}V${y + r}A${r} ${r} 0 0 1 ${x + r} ${y}Z`;
}

/** How much of a box the window shows: 2 for all of it, 1 for a part, 0 for nothing. */
export function inView(box, viewport) {
  const right = box.x + box.width;
  const bottom = box.y + box.height;
  if (box.x >= 0 && box.y >= 0 && right <= viewport.width && bottom <= viewport.height) return 2;
  return right > 0 && bottom > 0 && box.x < viewport.width && box.y < viewport.height ? 1 : 0;
}

/** The area of a target, a little larger than the element. */
function holeOf(element) {
  const box = element.getBoundingClientRect();
  return { x: box.x - PADDING, y: box.y - PADDING, width: box.width + 2 * PADDING, height: box.height + 2 * PADDING };
}

function isVisible(element) {
  if (!element.isConnected) return false;
  const box = element.getBoundingClientRect();
  return box.width > 0 && box.height > 0 && (element.checkVisibility?.({ visibilityProperty: true }) ?? true);
}

const named = (name) => [...document.querySelectorAll(`[data-guide="${CSS.escape(name)}"]`)];

const tabbables = (element) => [...(element.matches(FOCUSABLE) ? [element] : []), ...element.querySelectorAll(FOCUSABLE)].filter(isVisible);

/**
 * Calls `onChange` in the next frame after something that can move, show or hide an element, and asks for no frame while the page rests. `observe` says
 * what to follow: the elements whose place matters, and the ones whose size does (one that is not displayed gets a size when it is).
 */
export function watch(root, onChange) {
  const abort = new AbortController();
  const places = new Map();
  let sizes = new Set();
  let frame = 0;
  const schedule = () => {
    frame ||= requestAnimationFrame(() => {
      frame = 0;
      onChange();
    });
  };
  // Captured: most of these events do not bubble. A popover opens with a "toggle" and no change of the markup.
  for (const type of ['scroll', 'load', 'toggle', 'transitionend', 'animationend']) document.addEventListener(type, schedule, { signal: abort.signal, capture: true, passive: true });
  document.addEventListener('visibilitychange', schedule, { signal: abort.signal });
  window.addEventListener('resize', schedule, { signal: abort.signal });

  const mutations = new MutationObserver((records) => {
    // The dialog that held the guide was removed: bring it back now, before the next call from .NET looks for it.
    if (!root.isConnected) onChange();
    else if (records.some((record) => !root.contains(record.target))) schedule();
  });
  mutations.observe(document, { subtree: true, childList: true, attributes: true, characterData: true });
  const resizes = new ResizeObserver(schedule);

  return {
    observe(placed, sized) {
      const next = new Set([...placed, ...sized]);
      for (const element of sizes) if (!next.has(element)) resizes.unobserve(element);
      for (const element of next) if (!sizes.has(element)) resizes.observe(element);
      sizes = next;
      for (const [element, place] of places) {
        if (placed.includes(element)) continue;
        place.disconnect();
        places.delete(element);
      }
      for (const element of placed) {
        if (!places.has(element)) places.set(element, observePlace(element, schedule));
        places.get(element).refresh();
      }
    },
    stop() {
      cancelAnimationFrame(frame);
      abort.abort();
      mutations.disconnect();
      resizes.disconnect();
      for (const place of places.values()) place.disconnect();
      places.clear();
    },
  };
}

const STEPS = Array.from({ length: 101 }, (_, i) => i / 100);

/**
 * Says when an element is no longer where it was, whatever moved it (an animation, an element above it that grew): an intersection observer whose root is
 * cut to the place of the element sees it leave. `refresh` cuts it again after a move.
 */
function observePlace(element, onMove) {
  let observer = null;
  let place = '';
  const read = () => {
    const { x, y, width, height } = element.getBoundingClientRect();
    const { clientWidth, clientHeight } = document.documentElement;
    return [y, clientWidth - x - width, clientHeight - y - height, x];
  };
  return {
    refresh() {
      const insets = read();
      if (insets.join() === place) return;
      place = insets.join();
      observer?.disconnect();
      let first = true;
      const onIntersect = () => {
        // The first call comes by itself: it says something only when the element moved since.
        if (!first || read().join() !== place) onMove();
        first = false;
      };
      const rootMargin = insets.map((inset) => `${-Math.floor(inset)}px`).join(' ');
      observer = new IntersectionObserver(onIntersect, { root: document, rootMargin, threshold: STEPS });
      observer.observe(element);
    },
    disconnect: () => observer?.disconnect(),
  };
}

// The modal dialogs that are open, from the bottom to the top. The page does not say which one is on top: one that opens during the guide is above the
// ones before it, and the ones that were there are taken in the order of the page, where a dialog opened from another one is inside it or after it.
let modals = [];

/** The modal dialog on top. It makes everything outside it unavailable, so the guide has to be in it. */
function topModal() {
  const open = new Set(document.querySelectorAll('dialog:modal'));
  modals = modals.filter((dialog) => open.delete(dialog));
  modals.push(...open);
  return modals.at(-1) ?? null;
}

let current = null;
let returnTo = null;
// The dialog that holds the last step that was shown.
let lastModal = null;
// Where Blazor rendered the guide. Only the element of the guide moves, and it is the only child of this one, so Blazor never misses it.
const homes = new WeakMap();

const part = (root, name) => root.querySelector(`[data-slot="guide-${name}"]`);

function atHome(root) {
  if (!homes.has(root)) homes.set(root, root.parentElement);
  if (!root.isConnected) settle(root, null);
}

function begin(root) {
  atHome(root);
  if (current) {
    stop();
    return;
  }
  returnTo = document.activeElement === document.body ? null : document.activeElement;
  lastModal = null;
  // The beacons keep the list up to date between two guides.
  if (!beacons) modals = [];
}

/**
 * Shows a step. `root` is the element of KlyGuideProvider, already rendered with the card of the step. The step stays invisible until its target is
 * on the page; `dotnet` hears "TargetMissing" when it does not come in `timeout` milliseconds, and "TargetLost" when it was there and left.
 */
export function show(root, dotnet, step) {
  // Not found: it was in a dialog that has just been removed.
  root ??= current?.root;
  if (!root) return;
  begin(root);
  if (!root.isConnected) return;
  const state = { root, dotnet, step, target: null, seen: false, touched: false, held: false, timer: 0, since: 0, left: step.timeout, layout: '', view: 0, drawn: '', watcher: null, abort: new AbortController() };
  current = state;
  const { signal } = state.abort;
  document.addEventListener('keydown', (event) => onKeyDown(state, event), { signal });
  document.addEventListener('focusin', (event) => onFocusIn(state, event), { signal });
  for (const type of ['keydown', 'pointerdown', 'click']) document.addEventListener(type, () => (state.touched ||= state.seen), { signal, capture: true });
  // Captured, so that a handler of the app that stops the event does not stop the guide.
  document.addEventListener('click', (event) => onClick(state, event), { signal, capture: true });
  state.watcher = watch(root, () => update(state));
  update(state);
}

/** Hides the card while .NET prepares the next step: `show` follows. The page stays dark for a moment, so that a quick preparation does not flash. */
export function wait(root) {
  root ??= current?.root;
  if (!root) return;
  begin(root);
  current = { root, watcher: null, abort: new AbortController(), timer: 0 };
  current.timer = setTimeout(() => conceal({ root }), GRACE);
}

/** Hides the guide and gives the focus back to the element that had it before the first step. */
export function hide() {
  if (!current) return;
  const { root } = current;
  const held = root.contains(document.activeElement) || document.activeElement === document.body;
  stop();
  conceal({ root });
  if (held && returnTo?.isConnected) returnTo.focus({ preventScroll: true });
  returnTo = null;
}

function stop() {
  clearTimeout(current.timer);
  current.watcher?.stop();
  current.abort.abort();
  current = null;
}

function update(state) {
  if (current !== state) return;
  const { root, step } = state;
  const modal = topModal();
  const usable = (element) => isVisible(element) && (!modal || modal.contains(element));
  let hidden = [];
  if (step.target !== null && !(state.target && usable(state.target))) {
    // Blazor can replace the element: look for it again as soon as it is gone. The first visible one counts, since a menu written once for the desktop
    // and once for the phone has two.
    const elements = named(step.target);
    state.target = elements.find(usable) ?? null;
    if (!state.target) hidden = elements;
  }
  // A step without a target stays in the dialog of the step before it.
  const ready = step.target === null ? !modal || modal === lastModal : state.target !== null;
  state.watcher.observe(state.target ? [state.target] : [], [...hidden, document.documentElement, part(root, 'card')].filter(Boolean));
  if (ready) state.left = step.timeout;
  // Time does not count in a hidden tab, nor while a dialog covers the target: the user has to close it first. The dialog of the step before is the page
  // of this one too, so a target that is nowhere is missing there.
  const covered = modal && (modal !== lastModal || hidden.some(isVisible));
  count(state, !ready && !document.hidden && !covered);
  if (!ready) {
    conceal(state);
    return;
  }
  lastModal = modal;
  settle(root, modal, state);
  // Blazor removed the guide: it ended, and "hide" comes next.
  if (root.isConnected) draw(state);
}

/** Runs the time a target has to come, or stops it where it is. */
function count(state, waiting) {
  if (waiting === (state.timer !== 0) || (waiting && state.left === Infinity)) return;
  if (waiting) {
    state.since = performance.now();
    state.timer = setTimeout(() => expire(state), Math.min(state.left, 2 ** 31 - 1));
    return;
  }
  clearTimeout(state.timer);
  state.timer = 0;
  if (state.target === null) state.left = Math.max(0, state.left - (performance.now() - state.since));
}

function expire(state) {
  state.timer = 0;
  // Said once, until the target comes.
  state.left = Infinity;
  // A last look, for an element that a style sheet shows without an event.
  update(state);
  if (current === state && state.left === Infinity) state.dotnet.invokeMethodAsync(state.seen ? 'TargetLost' : 'TargetMissing', state.step.id);
}

function conceal(state) {
  close(state);
  settle(state.root, null, state);
}

function close(state) {
  const { root } = state;
  if (!root.matches(':popover-open')) return;
  state.held ||= root.contains(document.activeElement);
  root.hidePopover();
}

/** Puts the guide in the modal dialog that holds its target, or back where Blazor rendered it. When Blazor removed that place, the guide goes too. */
function settle(root, modal, state = { root }) {
  const place = modal ?? homes.get(root);
  if (root.isConnected && root.parentElement === place) return;
  close(state);
  if (place?.isConnected) place.append(root);
  else root.remove();
}

function draw(state) {
  const { root, step, target } = state;
  const card = part(root, 'card');
  if (!card) return;
  const opening = !root.matches(':popover-open');
  if (opening) root.showPopover();
  if (target) follow(state);

  const viewport = windowSize();
  const size = { width: card.offsetWidth, height: card.offsetHeight };
  const hole = target ? holeOf(target) : null;
  // Runs after anything that can have moved the target: write only what changed.
  const drawn = JSON.stringify([viewport, size, hole]);
  if (drawn !== state.drawn) {
    state.drawn = drawn;
    const mask = part(root, 'mask');
    mask.style.clipPath = `path(evenodd, "${maskPath(viewport, hole)}")`;
    for (const element of [part(root, 'blocker'), part(root, 'highlight')]) {
      element.hidden = !hole;
      if (hole) Object.assign(element.style, { left: `${hole.x}px`, top: `${hole.y}px`, width: `${hole.width}px`, height: `${hole.height}px` });
    }
    const spot = hole
      ? place(hole, size, viewport, step.placement, getComputedStyle(root).direction === 'rtl')
      : { side: 'center', x: Math.round((viewport.width - size.width) / 2), y: Math.round((viewport.height - size.height) / 2) };
    card.style.left = `${spot.x}px`;
    card.style.top = `${spot.y}px`;
    card.dataset.side = spot.side;
  }
  // Each step is a new dialog: focusing it makes a screen reader read its title and text. One that comes back takes the focus it had, or that nothing has.
  if (!state.seen || (opening && (state.held || document.activeElement === document.body))) card.focus({ preventScroll: true });
  state.seen = true;
  state.held = false;
}

const windowSize = () => ({ width: document.documentElement.clientWidth, height: window.innerHeight });

/**
 * Scrolls to the target when the step opens, and again when a new size of the window (a rotated phone, a keyboard) pushes it out of view. A target the
 * user scrolled away from stays there. The size is the one of the root element, which the address bar of a phone does not change while the user scrolls.
 */
function follow(state) {
  const { target } = state;
  const { clientWidth, clientHeight } = document.documentElement;
  const layout = `${clientWidth}x${clientHeight}`;
  const resized = state.seen && layout !== state.layout;
  state.layout = layout;
  if (!state.seen) reveal(target, matchMedia('(prefers-reduced-motion: reduce)').matches ? 'auto' : 'smooth');
  else if (resized && inView(target.getBoundingClientRect(), windowSize()) < state.view) {
    // At once: the page has just jumped anyway, and a second change of size would leave a smooth scroll at the wrong place.
    // In a form, the field the user types in matters more than the middle of the form.
    reveal(target.contains(document.activeElement) ? document.activeElement : target, 'instant');
  }
  state.view = inView(target.getBoundingClientRect(), windowSize());
}

function reveal(element, behavior) {
  if (inView(element.getBoundingClientRect(), windowSize()) < 2) element.scrollIntoView({ block: 'center', inline: 'nearest', behavior });
}

function onKeyDown(state, event) {
  const { root, step, target } = state;
  if (!root.matches(':popover-open')) return;
  if (event.key === 'Escape') {
    // In a dialog, the dialog can have refused the key for itself. It is for the guide when it comes from the card.
    if (event.defaultPrevented && !(lastModal && root.contains(event.target))) return;
    // A menu or a list the user opened in the target closes first.
    if (document.querySelector('[popover]:not([popover="manual"]):popover-open')) return;
    // The dialog behind the guide stays open.
    if (lastModal) event.preventDefault();
    if (step.dismissible) state.dotnet.invokeMethodAsync('Escape', step.id);
    return;
  }
  if (event.defaultPrevented) return;
  if (event.key !== 'Tab') return;
  const card = part(root, 'card');
  const items = [...tabbables(card), ...(step.usable && target ? tabbables(target) : [])];
  const active = document.activeElement;
  const index = items.indexOf(active);
  // The focus is in something the target opened (a list, a menu): it has its own keyboard.
  if (index < 0 && active !== card && active !== document.body && step.usable) return;
  event.preventDefault();
  if (items.length === 0) card.focus();
  else if (index < 0) items[event.shiftKey ? items.length - 1 : 0].focus();
  else items[(index + (event.shiftKey ? -1 : 1) + items.length) % items.length].focus();
}

// The page behind the mask is not available: focus that lands in it by other means (a script, the address bar) comes back.
function onFocusIn(state, event) {
  const { root, step, target } = state;
  if (root.contains(event.target) || !root.matches(':popover-open')) return;
  if (step.usable) {
    // What the user opens from the target (a list, a menu) can take the focus. Before the user did anything, it is the page that takes it, such as
    // FocusOnNavigate after the guide led to another page: a screen reader would read the title of the page in place of the step.
    if (target?.contains(event.target)) state.touched = true;
    if (state.touched) return;
  }
  part(root, 'card')?.focus({ preventScroll: true });
}

function onClick(state, event) {
  const { step, target } = state;
  if (!step.advanceOnClick || state.clicked || !target?.contains(event.target)) return;
  state.clicked = true;
  state.dotnet.invokeMethodAsync('TargetClicked', step.id);
}

// Beacons: the dots of KlyGuideBeacons, in one layer over the page.

let beacons = null;

/**
 * Puts the dots of `root` on their targets and the card of the open one beside its target. `items` are { id, target, placement } and `open` is the id of the
 * open beacon or null; `dotnet` hears "Close" when the user leaves the card with Escape or a click elsewhere. Call it after each render that changes them.
 */
export function showBeacons(root, dotnet, items, open) {
  root ??= beacons?.root;
  if (!root) return;
  if (beacons && beacons.root !== root) hideBeacons();
  atHome(root);
  if (!root.isConnected) return;
  if (!beacons) {
    if (!current) modals = [];
    const state = (beacons = { root, held: false, abort: new AbortController() });
    const { signal } = state.abort;
    state.watcher = watch(root, () => updateBeacons(state));
    document.addEventListener('keydown', (event) => onBeaconKey(state, event), { signal });
    document.addEventListener('pointerdown', (event) => onBeaconAway(state, event), { signal, capture: true });
  }
  const last = beacons.open ?? null;
  Object.assign(beacons, { dotnet, items, open, entering: open !== null && open !== last });
  updateBeacons(beacons);
  // The card was closed with the focus in it, and the focus went with it.
  if (last !== null && open === null && document.activeElement === document.body) root.querySelector(`[data-beacon="${CSS.escape(last)}"]`)?.focus({ preventScroll: true });
}

export function hideBeacons() {
  if (!beacons) return;
  const { root, watcher, abort } = beacons;
  watcher.stop();
  abort.abort();
  beacons = null;
  close({ root });
  settle(root, null);
}

/** Gives the focus to a target, or to the first element in it that takes it. */
export function focusTarget(name) {
  const target = named(name).find(isVisible);
  if (target) tabbables(target)[0]?.focus({ preventScroll: true });
}

function updateBeacons(state) {
  if (beacons !== state) return;
  const { root, items } = state;
  const modal = topModal();
  const viewport = windowSize();
  const rtl = getComputedStyle(root.isConnected ? root : document.documentElement).direction === 'rtl';
  const placed = [];
  const hidden = [];
  const spots = new Map();
  for (const item of items) {
    const elements = named(item.target);
    const target = elements.find((element) => isVisible(element) && (!modal || modal.contains(element)));
    if (!target) {
      hidden.push(...elements);
      continue;
    }
    placed.push(target);
    const spot = spotOf(root, target, viewport, rtl);
    if (spot) spots.set(item.id, { ...spot, target });
  }
  const card = part(root, 'beacon-card');
  state.watcher.observe([...new Set(placed)], [...hidden, document.documentElement, card].filter(Boolean));
  settle(root, spots.size > 0 ? modal : null, state);
  // Blazor removed the beacons.
  if (!root.isConnected) {
    hideBeacons();
    return;
  }
  for (const item of items) put(root.querySelector(`[data-beacon="${CSS.escape(item.id)}"]`), spots.get(item.id));
  if (spots.size === 0) {
    close(state);
    return;
  }
  const opening = !root.matches(':popover-open');
  if (opening) root.showPopover();
  const spot = spots.get(state.open);
  if (!card) return;
  const { placement } = items.find((item) => item.id === state.open) ?? {};
  put(card, spot && place(holeOf(spot.target), { width: card.offsetWidth, height: card.offsetHeight }, viewport, placement, rtl));
  if (spot && (state.entering || (opening && state.held))) {
    card.focus({ preventScroll: true });
    state.entering = false;
  }
  state.held = false;
}

/**
 * Where the dot of a target goes: its top corner, at the end of the line. Null when the user cannot see that corner: out of the window, cut by a container
 * that scrolls, or under something else, such as a header that stays in place or an open menu.
 */
function spotOf(root, target, viewport, rtl) {
  const box = target.getBoundingClientRect();
  const x = rtl ? box.x : box.x + box.width;
  // In from the corner, on the target itself.
  const [nearX, nearY] = [Math.min(4, box.width / 2), Math.min(4, box.height / 2)];
  const seen = { x: rtl ? x + nearX : x - nearX, y: box.y + nearY };
  if (seen.x < 0 || seen.y < 0 || seen.x >= viewport.width || seen.y >= viewport.height) return null;
  const top = document.elementsFromPoint(seen.x, seen.y).find((element) => !root.contains(element));
  // A round corner, or a target the pointer goes through, shows what is behind it: an element around it.
  if (!top || !(target.contains(top) || top.contains(target)) || isCut(target, seen)) return null;
  return { x: Math.round(clamp(x, MARGIN + 4, viewport.width - MARGIN - 4)), y: Math.round(clamp(box.y, MARGIN + 4, viewport.height - MARGIN - 4)) };
}

// What a container cuts off is not drawn there, and the hit test finds an element around the container.
function isCut(target, { x, y }) {
  for (let parent = target.parentElement; parent && parent !== document.body; parent = parent.parentElement) {
    if (getComputedStyle(parent).overflow === 'visible') continue;
    const box = parent.getBoundingClientRect();
    if (x < box.x || y < box.y || x > box.x + box.width || y > box.y + box.height) return true;
  }
  return false;
}

/** Puts an element at a place, or hides it. Runs after anything that moves on the page: writes only what changed. */
function put(element, spot) {
  if (!element) return;
  if (!spot) {
    if ('shown' in element.dataset) delete element.dataset.shown;
    return;
  }
  const [left, top] = [`${spot.x}px`, `${spot.y}px`];
  if (element.style.left !== left) element.style.left = left;
  if (element.style.top !== top) element.style.top = top;
  if (!('shown' in element.dataset)) element.dataset.shown = '';
}

const closeBeacon = (state) => state.dotnet.invokeMethodAsync('Close', state.open);

function onBeaconKey(state, event) {
  if (event.key !== 'Escape' || event.defaultPrevented || state.open === null) return;
  // A menu that opened since, or the dialog behind, has the key for itself unless the user is in the card.
  if (!part(state.root, 'beacon-card')?.contains(document.activeElement)) return;
  event.preventDefault();
  closeBeacon(state);
}

function onBeaconAway(state, event) {
  // The dots open and close by themselves.
  if (state.open !== null && !state.root.contains(event.target)) closeBeacon(state);
}

// Progress. The storage can be blocked (a private window, a policy) or full: the guides then work and start again with the next visit.

function read(key) {
  try {
    const entries = JSON.parse(localStorage.getItem(key) ?? '[]');
    return Array.isArray(entries) ? entries : [];
  } catch {
    return [];
  }
}

function write(key, entries) {
  try {
    localStorage.setItem(key, JSON.stringify(entries));
    return true;
  } catch {
    return false;
  }
}

/** The stored progress, as the JSON that GuideProgress.Deserialize reads. */
export const load = (key) => JSON.stringify(read(key));

/** Adds or replaces the entry of one guide. Reads the storage again first: another tab can have written to it. Returns whether the browser kept it. */
export function save(key, json) {
  const [entry] = JSON.parse(json);
  return write(key, [...read(key).filter((e) => e?.guideId !== entry.guideId), entry]);
}

/** Forgets one guide. Returns whether the browser kept the change. */
export const remove = (key, guideId) => write(key, read(key).filter((e) => e?.guideId !== guideId));
