// The geometry, the focus, the scroll and the storage of the browser module: node --test tests/js/*.test.mjs
import { test, beforeEach, afterEach, mock } from 'node:test';
import assert from 'node:assert/strict';
import { place, maskPath, inView, show, wait, hide, showBeacons, hideBeacons, focusTarget, load, save, remove } from '../../src/Klyroo.Guides/wwwroot/klyroo-guides.js';

const viewport = { width: 1000, height: 800 };
const card = { width: 300, height: 200 };
const at = (x, y, width = 100, height = 40) => ({ x, y, width, height });

test('the card goes on the preferred side, centered on the target', () => {
  assert.deepEqual(place(at(450, 300), card, viewport, 'bottom'), { side: 'bottom', x: 350, y: 352 });
  assert.deepEqual(place(at(450, 300), card, viewport, 'top'), { side: 'top', x: 350, y: 88 });
  assert.deepEqual(place(at(450, 300), card, viewport, 'end'), { side: 'right', x: 562, y: 220 });
});

test('start and end follow the reading direction', () => {
  assert.equal(place(at(450, 300), card, viewport, 'start').side, 'left');
  assert.equal(place(at(450, 300), card, viewport, 'start', true).side, 'right');
  assert.equal(place(at(450, 300), card, viewport, 'end', true).side, 'left');
});

test('the card moves to the opposite side, then to the others, when there is no room', () => {
  assert.equal(place(at(450, 740), card, viewport, 'bottom').side, 'top');
  assert.equal(place(at(10, 0, 100, 800), card, viewport, 'bottom').side, 'right');
});

test('the card stays in the page near an edge, and over a target that fills the page', () => {
  assert.equal(place(at(0, 300), card, viewport, 'bottom').x, 8);
  assert.equal(place(at(950, 300), card, viewport, 'bottom').x, 692);
  const over = place(at(0, 0, 1000, 800), card, viewport, 'bottom');
  assert.ok(over.x >= 8 && over.x + card.width <= 992 && over.y >= 8 && over.y + card.height <= 792);
  // A card larger than the window keeps its title and its close button visible.
  assert.deepEqual(place(at(10, 10), { width: 1200, height: 900 }, viewport).x, 8);
});

test('the mask covers the page and leaves a hole around the target', () => {
  assert.equal(maskPath(viewport, null), 'M0 0H1000V800H0Z');
  const path = maskPath(viewport, at(10, 20, 100, 40), 8);
  assert.ok(path.startsWith('M0 0H1000V800H0ZM18 20H102'));
  assert.ok(!maskPath(viewport, at(10, 20, 6, 6), 8).includes('NaN'));
});

test('a box is in the window entirely, in part, or not', () => {
  assert.equal(inView(at(10, 10), viewport), 2);
  assert.equal(inView(at(10, 780), viewport), 1);
  assert.equal(inView(at(10, 0, 100, 900), viewport), 1);
  assert.equal(inView(at(10, 800), viewport), 0);
  assert.equal(inView(at(10, -40), viewport), 0);
});

/**
 * Shows a step on a page with one heading and one target, 1000 px down, in a window of 800 px. There is no browser here: only what the module reads of the
 * page exists, and a scroll is instant. The observers call back when the test says so, and `frame()` draws the next frame when the module asked for one.
 */
function openStep(step, { modal = null } = {}) {
  const page = { scroll: 0, focused: null, listeners: {}, next: null, frames: 0, said: [], modals: [], targets: null, observers: [] };
  const element = (top, height, parts = {}) => ({
    isConnected: true, style: {}, dataset: {}, offsetWidth: 300, offsetHeight: 200, visible: true, parentElement: null, kids: Object.values(parts),
    contains(other) { return other === this || this.kids.some((kid) => kid.contains(other)); },
    querySelector: (selector) => parts[/guide-(\w+)/.exec(selector)[1]],
    getBoundingClientRect() { return this.visible ? { x: 20, y: top - page.scroll, width: 200, height } : { x: 0, y: 0, width: 0, height: 0 }; },
    scrollIntoView() { page.scrollTo(top + height / 2 - window.innerHeight / 2); },
    append(kid) {
      kid.remove();
      Object.assign(kid, { parentElement: this, isConnected: true });
      this.kids.push(kid);
    },
    remove() {
      if (this.parentElement) this.parentElement.kids = this.parentElement.kids.filter((kid) => kid !== this);
      Object.assign(this, { parentElement: null, isConnected: false });
    },
    focus() {
      page.focused = this;
      page.send('focusin', this);
    },
  });
  page.element = element;
  page.send = (type, target, more = {}) => {
    const event = { type, target, defaultPrevented: false, preventDefault() { this.defaultPrevented = true; }, ...more };
    (page.listeners[type] ?? []).forEach((listener) => listener(event));
    return event;
  };
  page.frame = () => {
    const draw = page.next;
    page.next = null;
    draw?.(performance.now());
  };
  page.scrollTo = (y) => {
    page.scroll = y;
    page.send('scroll', document);
    page.frame();
  };
  page.change = (target = document.body) => {
    page.observers.filter((o) => o.kind === 'mutation' && o.on).forEach((o) => o.callback([{ target }]));
    page.frame();
  };
  page.resize = (width, height) => {
    window.innerHeight = height;
    document.documentElement = { clientWidth: width, clientHeight: height };
    page.send('resize', window);
    page.frame();
  };
  page.following = () => page.observers.filter((o) => o.on && o.elements.size > 0);
  page.targetTop = () => page.target.getBoundingClientRect().y;
  page.openModal = (...kids) => {
    const dialog = element(0, 800);
    kids.forEach((kid) => dialog.append(kid));
    page.modals.push(dialog);
    return dialog;
  };

  page.heading = element(0, 40);
  page.field = element(1010, 20);
  page.target = element(1000, 40, { field: page.field });
  page.card = element(0, 200);
  let open = false;
  page.root = element(0, 0, { card: page.card, mask: element(0, 0), blocker: element(0, 0), highlight: element(0, 0) });
  Object.assign(page.root, { matches: () => open, showPopover: () => (open = true), hidePopover: () => (open = false) });
  page.home = element(0, 0);
  page.home.append(page.root);
  if (modal) modal(page);

  const observer = (kind) => class {
    constructor(callback, options) { Object.assign(this, { kind, callback, options, on: true, elements: new Set() }); page.observers.push(this); }
    observe(target) { this.elements.add(target); }
    unobserve(target) { this.elements.delete(target); }
    disconnect() { this.on = false; }
  };
  globalThis.MutationObserver = observer('mutation');
  globalThis.ResizeObserver = observer('resize');
  globalThis.IntersectionObserver = observer('intersection');
  globalThis.CSS = { escape: (text) => text };
  globalThis.matchMedia = () => ({ matches: true });
  globalThis.getComputedStyle = () => ({ direction: 'ltr' });
  globalThis.requestAnimationFrame = (draw) => ((page.next = draw), ++page.frames);
  globalThis.cancelAnimationFrame = () => (page.next = null);
  const listen = (type, listener, { signal } = {}) => {
    (page.listeners[type] ??= []).push(listener);
    signal?.addEventListener('abort', () => (page.listeners[type] = page.listeners[type].filter((l) => l !== listener)));
  };
  globalThis.window = { innerHeight: 800, addEventListener: listen };
  globalThis.document = {
    body: element(0, 0),
    hidden: false,
    documentElement: { clientWidth: 1000, clientHeight: 800 },
    get activeElement() { return page.focused; },
    querySelector: () => null,
    querySelectorAll: (selector) => (selector === 'dialog:modal' ? page.modals : (page.targets ?? [page.target])),
    addEventListener: listen,
  };
  page.dotnet = { invokeMethodAsync: (name, id) => page.said.push(`${name} ${id}`) };
  page.show = (more) => show(page.root, page.dotnet, { id: 'step', target: 'target', placement: 'bottom', timeout: 1000, dismissible: true, usable: true, advanceOnClick: false, ...step, ...more });
  page.isOpen = () => open;
  page.show();
  page.frame();
  return page;
}

afterEach(() => {
  hide();
  mock.timers.reset();
});

test('a page that takes the focus when the step opens gives it back to the card', () => {
  for (const usable of [true, false]) {
    const page = openStep({ usable });
    assert.equal(page.focused, page.card);
    page.heading.focus();
    assert.equal(page.focused, page.card);
    hide();
  }
});

test('once the user acts, what the target opens can take the focus', () => {
  for (const act of [(p) => p.send('pointerdown', p.target), (p) => p.send('keydown', p.card), (p) => p.send('click', p.target), (p) => p.field.focus()]) {
    const page = openStep();
    act(page);
    page.heading.focus();
    assert.equal(page.focused, page.heading);
    hide();
  }
});

test('the target comes back into view when a new size of the window pushes it out', () => {
  const page = openStep();
  assert.equal(page.targetTop(), 380);
  page.resize(800, 300);
  assert.equal(page.targetTop(), 130);
  page.resize(1000, 800);
  assert.equal(inView(page.target.getBoundingClientRect(), viewport), 2);
});

test('a target the user scrolled away from stays there', () => {
  const page = openStep();
  page.scrollTo(0);
  page.resize(800, 300);
  assert.equal(page.scroll, 0);
});

test('the address bar of a phone, which changes the window and not the layout, scrolls nothing', () => {
  const page = openStep();
  page.scrollTo(230);
  window.innerHeight = 740;
  page.send('resize', window);
  page.frame();
  assert.equal(page.scroll, 230);
});

const holeTop = (page) => parseInt(part(page, 'highlight').style.top);
const part = (page, name) => page.root.querySelector(`[data-slot="guide-${name}"]`);

test('a page at rest asks for no frame, and the target is followed when something moves it', () => {
  const page = openStep();
  page.frame();
  const drawn = page.frames;
  assert.equal(page.next, null);
  // The changes the guide makes to its own card are no news.
  page.change(page.card);
  assert.equal(page.frames, drawn);

  page.scrollTo(page.scroll - 100);
  assert.equal(holeTop(page), 480 - 6);
  // An element above it grew: the page changes, or the intersection observer sees the target leave its place.
  for (const say of [() => page.change(), () => page.following().filter((o) => o.kind === 'intersection').forEach((o) => { o.callback(); o.callback(); })]) {
    page.scroll -= 50;
    say();
    page.frame();
    assert.equal(holeTop(page), page.targetTop() - 6);
  }
  assert.equal(page.next, null);
});

test('the place of the target is followed by one observer, cut to it, and by none after the end', () => {
  const page = openStep();
  page.scrollTo(700);
  const places = page.following().filter((o) => o.kind === 'intersection');
  assert.equal(places.length, 1);
  assert.equal(places[0].options.rootMargin, '-300px -780px -460px -20px');
  // The call every observer makes by itself says nothing when the target is where it was.
  places[0].callback();
  assert.equal(page.next, null);
  hide();
  assert.deepEqual(page.following(), []);
  assert.ok(page.observers.every((o) => !o.on));
  assert.ok(Object.values(page.listeners).every((l) => l.length === 0));
});

test('a target that Blazor replaces is found again, and one that comes later is waited for', () => {
  mock.timers.enable({ apis: ['setTimeout'] });
  const page = openStep();
  const other = page.element(500, 40);
  page.targets = [other];
  page.target.isConnected = false;
  page.change();
  assert.ok(page.isOpen());
  assert.equal(holeTop(page), 500 - page.scroll - 6);

  page.targets = [];
  other.isConnected = false;
  page.change();
  assert.equal(page.isOpen(), false);
  mock.timers.tick(999);
  assert.deepEqual(page.said, []);
  mock.timers.tick(1);
  assert.deepEqual(page.said, ['TargetLost step']);
  mock.timers.tick(5000);
  assert.deepEqual(page.said, ['TargetLost step']);
});

test('a target that never comes is said missing once, and an element that is not displayed is watched', () => {
  mock.timers.enable({ apis: ['setTimeout'] });
  const page = openStep({}, { modal: (p) => (p.target.visible = false) });
  assert.equal(page.isOpen(), false);
  assert.ok(page.following().some((o) => o.kind === 'resize' && o.elements.has(page.target)));
  mock.timers.tick(1000);
  assert.deepEqual(page.said, ['TargetMissing step']);
  // It is still welcome.
  page.target.visible = true;
  page.change();
  assert.ok(page.isOpen());
});

test('time does not count in a hidden tab', () => {
  mock.timers.enable({ apis: ['setTimeout'] });
  const page = openStep({}, { modal: (p) => (p.targets = []) });
  document.hidden = true;
  page.send('visibilitychange', document);
  page.frame();
  mock.timers.tick(60_000);
  assert.deepEqual(page.said, []);
  document.hidden = false;
  page.send('visibilitychange', document);
  page.frame();
  mock.timers.tick(1000);
  assert.deepEqual(page.said, ['TargetMissing step']);
});

test('the guide goes into the modal dialog that holds the target, and back', () => {
  let dialog;
  const page = openStep({ dismissible: true }, { modal: (p) => (dialog = p.openModal(p.target)) });
  assert.equal(page.root.parentElement, dialog);
  assert.ok(page.isOpen());
  assert.equal(page.focused, page.card);
  // Escape is for the guide: the dialog stays, even when it refused the key for itself.
  assert.ok(page.send('keydown', page.card, { key: 'Escape' }).defaultPrevented);
  assert.ok(page.send('keydown', page.card, { key: 'Escape', defaultPrevented: true }).defaultPrevented);
  assert.deepEqual(page.said, ['Escape step', 'Escape step']);

  // A step without a target stays in the dialog, and goes back to the page with it.
  page.show({ id: 'next', target: null });
  assert.equal(page.root.parentElement, dialog);
  page.modals = [];
  page.change();
  assert.equal(page.root.parentElement, page.home);
  assert.ok(page.isOpen());
});

test('a modal dialog that does not hold the target hides the guide until it closes', () => {
  mock.timers.enable({ apis: ['setTimeout'] });
  const page = openStep();
  page.openModal();
  page.change();
  assert.equal(page.isOpen(), false);
  assert.equal(page.root.parentElement, page.home);
  mock.timers.tick(60_000);
  assert.deepEqual(page.said, []);
  page.modals = [];
  page.change();
  assert.ok(page.isOpen());

  // Of two dialogs, the last one that opened is on top, wherever it is in the page.
  const first = page.openModal(page.target);
  page.change();
  assert.equal(page.root.parentElement, first);
  page.modals.unshift(page.element(0, 0));
  page.change();
  assert.equal(page.isOpen(), false);
});

test('after a step in a dialog, a target behind it waits for the dialog to close, and one that is nowhere is missing', () => {
  mock.timers.enable({ apis: ['setTimeout'] });
  const page = openStep({}, { modal: (p) => p.openModal(p.target) });
  page.targets = [page.element(500, 40)];
  page.show({ id: 'behind', target: 'other' });
  assert.equal(page.isOpen(), false);
  mock.timers.tick(60_000);
  assert.deepEqual(page.said, []);
  page.targets = [];
  page.show({ id: 'nowhere', target: 'nothing' });
  mock.timers.tick(1000);
  assert.deepEqual(page.said, ['TargetMissing nowhere']);
});

test('a guide whose dialog is removed with it comes home at once', () => {
  let dialog;
  const page = openStep({}, { modal: (p) => (dialog = p.openModal(p.target)) });
  dialog.isConnected = page.root.isConnected = page.target.isConnected = false;
  page.modals = [];
  page.targets = [];
  // Before any frame: .NET can look for the element right after.
  page.observers.filter((o) => o.kind === 'mutation' && o.on).forEach((o) => o.callback([{ target: document.body }]));
  assert.equal(page.root.parentElement, page.home);
});

test('a guide that Blazor removes while it is in a dialog leaves nothing behind', () => {
  let dialog;
  const page = openStep({}, { modal: (p) => (dialog = p.openModal(p.target)) });
  assert.ok(dialog.contains(page.root));
  page.home.isConnected = false;
  hide();
  assert.equal(dialog.contains(page.root), false);
  assert.equal(page.root.isConnected, false);
});

test('between two steps the page stays dark for a moment, then hides the guide', () => {
  mock.timers.enable({ apis: ['setTimeout'] });
  const page = openStep();
  wait(page.root);
  mock.timers.tick(150);
  assert.ok(page.isOpen());
  page.show({ id: 'next' });
  mock.timers.tick(500);
  assert.ok(page.isOpen());

  wait(page.root);
  mock.timers.tick(200);
  assert.equal(page.isOpen(), false);
  page.show({ id: 'last' });
  assert.ok(page.isOpen());
  assert.equal(page.focused, page.card);
});

test('the focus goes back to where it was before the first step, whatever came between', () => {
  const page = openStep();
  hide();
  const button = page.element(0, 20);
  page.focused = button;
  wait(page.root);
  page.show();
  page.show({ id: 'next' });
  assert.equal(page.focused, page.card);
  hide();
  assert.equal(page.focused, button);
});

/** The page of `openStep` with beacons in place of the step: one per target that `build` returns, by name. */
function openBeacons(build) {
  const page = openStep();
  hide();
  page.scroll = 0;
  const targets = build(page.element);
  const names = Object.keys(targets);
  const parts = Object.fromEntries(names.map((name) => [name, page.element(0, 24)]));
  let up = false;
  const card = page.element(0, 100);
  const layer = page.element(0, 0, parts);
  Object.assign(layer, {
    matches: () => up,
    showPopover: () => (up = true),
    hidePopover: () => (up = false),
    querySelector: (selector) => parts[/data-beacon="(\w+)"/.exec(selector)?.[1]] ?? (/guide-beacon-card/.test(selector) && page.open !== null ? card : undefined),
  });
  layer.kids.push(card);
  page.home.append(layer);
  for (const target of Object.values(targets)) if (target) target.parentElement = document.body;
  document.querySelectorAll = (selector) => (selector === 'dialog:modal' ? page.modals : [targets[/data-guide="(\w+)"/.exec(selector)[1]]].filter(Boolean));
  // The page is a white sheet with the targets on it, and what the test puts over them.
  page.over = [];
  document.elementsFromPoint = (x, y) => [layer, ...page.over, ...Object.values(targets)].filter((e) => {
    if (!e) return false;
    const box = e === layer ? { x: 0, y: 0, width: 1000, height: 800 } : e.getBoundingClientRect();
    return x >= box.x && x <= box.x + box.width && y >= box.y && y <= box.y + box.height;
  });
  globalThis.getComputedStyle = (element) => ({ direction: page.rtl ? 'rtl' : 'ltr', overflow: element.overflow ?? 'visible' });
  Object.assign(page, { layer, dots: parts, beaconCard: card, isUp: () => up });
  page.said.length = 0;
  page.render = (openNow, items = names) => {
    page.open = openNow;
    showBeacons(layer, page.dotnet, items.map((name) => ({ id: name, target: name, placement: 'bottom' })), openNow);
  };
  page.shown = () => names.filter((name) => 'shown' in parts[name].dataset);
  page.render(null);
  return page;
}

afterEach(hideBeacons);

test('a dot goes on the corner of its target, follows it, and asks for no frame at rest', () => {
  const beacons = openBeacons((element) => ({ a: element(300, 40), missing: null }));
  assert.deepEqual(beacons.shown(), ['a']);
  assert.deepEqual([beacons.dots.a.style.left, beacons.dots.a.style.top], ['220px', '300px']);
  const drawn = beacons.frames;
  assert.equal(beacons.next, null);
  beacons.scrollTo(100);
  assert.equal(beacons.dots.a.style.top, '200px');
  beacons.rtl = true;
  beacons.change();
  assert.equal(beacons.dots.a.style.left, '20px');
  assert.equal(beacons.frames, drawn + 2);
  assert.equal(beacons.next, null);
});

test('a dot hides with its target: out of the window, covered, cut by a container or not displayed', () => {
  let target;
  const beacons = openBeacons((element) => ({ a: (target = element(300, 40)) }));
  const hidden = () => {
    beacons.change();
    const none = beacons.shown().length === 0;
    assert.equal(beacons.isUp(), !none);
    return none;
  };
  assert.equal(hidden(), false);
  beacons.scrollTo(320);
  assert.ok(hidden());
  beacons.scrollTo(0);
  beacons.over = [beacons.element(280, 30)];
  assert.ok(hidden());
  beacons.over = [];
  assert.equal(hidden(), false);
  target.parentElement = Object.assign(beacons.element(100, 150), { overflow: 'auto', parentElement: document.body });
  assert.ok(hidden());
  target.parentElement = document.body;
  target.visible = false;
  assert.ok(hidden());
});

test('the text of a beacon takes the focus, and gives it back to the dot', () => {
  const beacons = openBeacons((element) => ({ a: element(300, 40) }));
  beacons.focused = beacons.dots.a;
  beacons.render('a');
  assert.equal(beacons.focused, beacons.beaconCard);
  assert.equal(beacons.beaconCard.style.top, `${300 + 40 + 6 + 12}px`);
  // It does not take it again when the page moves, or keep it.
  beacons.focused = beacons.heading;
  beacons.change();
  assert.equal(beacons.focused, beacons.heading);

  assert.equal(beacons.send('keydown', beacons.heading, { key: 'Escape' }).defaultPrevented, false);
  beacons.focused = beacons.beaconCard;
  assert.ok(beacons.send('keydown', beacons.beaconCard, { key: 'Escape' }).defaultPrevented);
  beacons.send('pointerdown', beacons.beaconCard);
  assert.deepEqual(beacons.said, ['Close a']);
  beacons.send('pointerdown', beacons.heading);
  assert.deepEqual(beacons.said, ['Close a', 'Close a']);
  // Blazor removes the card, and the browser moves the focus to the body.
  beacons.focused = document.body;
  beacons.render(null);
  assert.equal(beacons.focused, beacons.dots.a);
});

test('a beacon in a modal dialog shows there, and the others wait', () => {
  let b;
  const beacons = openBeacons((element) => ({ a: element(300, 40), b: (b = element(400, 40)) }));
  assert.deepEqual(beacons.shown(), ['a', 'b']);
  const dialog = beacons.openModal(b);
  beacons.change();
  assert.deepEqual(beacons.shown(), ['b']);
  assert.equal(beacons.layer.parentElement, dialog);
  beacons.modals = [];
  beacons.change();
  assert.deepEqual(beacons.shown(), ['a', 'b']);
  assert.equal(beacons.layer.parentElement, beacons.home);
});

test('the focus goes to a target, or to what takes it inside', () => {
  let button, field;
  openBeacons((element) => ({
    button: (button = Object.assign(element(300, 40), { matches: () => true, querySelectorAll: () => [] })),
    form: Object.assign(element(400, 40), { matches: () => false, querySelectorAll: () => [(field = element(410, 20))] }),
  }));
  focusTarget('button');
  assert.equal(document.activeElement, button);
  focusTarget('form');
  assert.equal(document.activeElement, field);
  focusTarget('nothing');
  assert.equal(document.activeElement, field);
});

let kept;
beforeEach(() => {
  kept = new Map();
  globalThis.localStorage = { getItem: (k) => kept.get(k) ?? null, setItem: (k, v) => kept.set(k, v) };
});

const entry = (guideId, version = 1) => JSON.stringify([{ guideId, version }]);

test('saving replaces the entry of the guide and keeps what another tab wrote', () => {
  assert.equal(save('k', entry('a')), true);
  assert.equal(save('k', entry('b')), true);
  assert.equal(save('k', entry('a', 2)), true);
  assert.deepEqual(JSON.parse(load('k')), [{ guideId: 'b', version: 1 }, { guideId: 'a', version: 2 }]);
  remove('k', 'b');
  assert.deepEqual(JSON.parse(load('k')), [{ guideId: 'a', version: 2 }]);
});

test('a storage that holds something else, or refuses, is no error', () => {
  kept.set('k', 'not json');
  assert.equal(load('k'), '[]');
  kept.set('k', '{"a":1}');
  assert.equal(load('k'), '[]');
  globalThis.localStorage = { getItem() { throw new Error('denied'); }, setItem() { throw new Error('denied'); } };
  assert.equal(load('k'), '[]');
  assert.equal(save('k', entry('a')), false);
});
