// The browser side of Klyroo.Guides: finds the target of a step, cuts it out of the mask, places the card beside it, keeps the keyboard in
// the guide, and keeps the progress in the local storage. The markup belongs to KlyGuideProvider; this module only moves it.

const MARGIN = 8;
const GAP = 12;
const PADDING = 6;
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

/** The first visible element with this name: a menu written once for the desktop and once for the phone has two. */
function findTarget(name) {
  for (const element of document.querySelectorAll(`[data-guide="${CSS.escape(name)}"]`)) {
    if (isVisible(element)) return element;
  }
  return null;
}

const tabbables = (element) => [...(element.matches(FOCUSABLE) ? [element] : []), ...element.querySelectorAll(FOCUSABLE)].filter(isVisible);

/** A native modal dialog makes everything outside it inert, the card of the guide included. */
const modalOpen = () => document.querySelector('dialog:modal') !== null;

let current = null;
let returnTo = null;

const part = (root, name) => root.querySelector(`[data-slot="guide-${name}"]`);

/**
 * Shows a step. `root` is the element of KlyGuideProvider, already rendered with the card of the step. The step stays invisible until its target is
 * on the page; `dotnet` hears "TargetMissing" when it does not come in `timeout` milliseconds, and "TargetLost" when it was there and left.
 */
export function show(root, dotnet, step) {
  if (!root?.isConnected) return;
  if (current) stop();
  else returnTo = document.activeElement === document.body ? null : document.activeElement;
  const state = { root, dotnet, step, target: null, seen: false, touched: false, waited: 0, last: 0, layout: '', view: 0, drawn: '', frame: 0, abort: new AbortController() };
  current = state;
  const { signal } = state.abort;
  document.addEventListener('keydown', (event) => onKeyDown(state, event), { signal });
  document.addEventListener('focusin', (event) => onFocusIn(state, event), { signal });
  for (const type of ['keydown', 'pointerdown', 'click']) document.addEventListener(type, () => (state.touched ||= state.seen), { signal, capture: true });
  // Captured, so that a handler of the app that stops the event does not stop the guide.
  document.addEventListener('click', (event) => onClick(state, event), { signal, capture: true });
  tick(state, performance.now());
}

/** Hides the guide and gives the focus back to the element that had it before the first step. */
export function hide() {
  if (!current) return;
  const { root } = current;
  const held = root.contains(document.activeElement) || document.activeElement === document.body;
  stop();
  if (root.matches(':popover-open')) root.hidePopover();
  if (held && returnTo?.isConnected) returnTo.focus({ preventScroll: true });
  returnTo = null;
}

function stop() {
  cancelAnimationFrame(current.frame);
  current.abort.abort();
  current = null;
}

function tick(state, now) {
  if (current !== state) return;
  // A hidden tab gets no frames: count at most a tenth of a second, so that coming back does not look like a long wait.
  const elapsed = state.last ? Math.min(now - state.last, 100) : 0;
  state.last = now;
  state.frame = requestAnimationFrame((time) => tick(state, time));
  if (modalOpen()) {
    conceal(state);
    return;
  }

  const { step } = state;
  if (step.target !== null) {
    // Blazor can replace the element: look for it again as soon as it is gone.
    if (!state.target || !isVisible(state.target)) state.target = findTarget(step.target);
    if (!state.target) {
      conceal(state);
      state.waited += elapsed;
      if (state.waited >= step.timeout) {
        state.waited = -Infinity;
        state.dotnet.invokeMethodAsync(state.seen ? 'TargetLost' : 'TargetMissing', step.id);
      }
      return;
    }
    state.waited = 0;
  }
  draw(state);
}

function conceal({ root }) {
  if (root.matches(':popover-open')) root.hidePopover();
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
  // Runs on each frame, for a target that moves with an animation, a scroll or new content: write only what changed.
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
  if (!state.seen) {
    state.seen = true;
    // Each step is a new dialog: focusing it makes a screen reader read its title and text.
    card.focus({ preventScroll: true });
  }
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
  if (event.defaultPrevented || !root.matches(':popover-open')) return;
  if (event.key === 'Escape') {
    // A menu or a list the user opened in the target closes first.
    if (step.dismissible && !document.querySelector('[popover]:not([popover="manual"]):popover-open')) state.dotnet.invokeMethodAsync('Escape', step.id);
    return;
  }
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
