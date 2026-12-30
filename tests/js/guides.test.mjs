// The geometry, the focus, the scroll and the storage of the browser module: node --test tests/js/*.test.mjs
import { test, beforeEach, afterEach } from 'node:test';
import assert from 'node:assert/strict';
import { place, maskPath, inView, show, hide, load, save, remove } from '../../src/Klyroo.Guides/wwwroot/klyroo-guides.js';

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
 * page exists, a scroll is instant, and `frame()` draws the next frame.
 */
function openStep(step) {
  const page = { scroll: 0, focused: null, listeners: {}, next: null };
  const element = (top, height, parts = {}) => ({
    isConnected: true, style: {}, dataset: {}, offsetWidth: 300, offsetHeight: 200,
    contains(other) { return other === this || Object.values(parts).includes(other); },
    querySelector: (selector) => parts[/guide-(\w+)/.exec(selector)[1]],
    getBoundingClientRect: () => ({ x: 20, y: top - page.scroll, width: 200, height }),
    scrollIntoView() { page.scroll = top + height / 2 - window.innerHeight / 2; },
    focus() {
      page.focused = this;
      page.send('focusin', this);
    },
  });
  page.send = (type, target) => (page.listeners[type] ?? []).forEach((listener) => listener({ target }));
  page.frame = () => page.next(performance.now());
  page.resize = (width, height) => {
    globalThis.window = { innerHeight: height };
    document.documentElement = { clientWidth: width, clientHeight: height };
    page.frame();
  };
  page.targetTop = () => page.target.getBoundingClientRect().y;

  page.heading = element(0, 40);
  page.field = element(1010, 20);
  page.target = element(1000, 40, { field: page.field });
  page.card = element(0, 200);
  let open = false;
  page.root = element(0, 0, { card: page.card, mask: element(0, 0), blocker: element(0, 0), highlight: element(0, 0) });
  Object.assign(page.root, { matches: () => open, showPopover: () => (open = true), hidePopover: () => (open = false) });

  globalThis.CSS = { escape: (text) => text };
  globalThis.matchMedia = () => ({ matches: true });
  globalThis.getComputedStyle = () => ({ direction: 'ltr' });
  globalThis.requestAnimationFrame = (draw) => ((page.next = draw), 1);
  globalThis.cancelAnimationFrame = () => {};
  globalThis.window = { innerHeight: 800 };
  globalThis.document = {
    body: element(0, 0),
    documentElement: { clientWidth: 1000, clientHeight: 800 },
    get activeElement() { return page.focused; },
    querySelector: () => null,
    querySelectorAll: () => [page.target],
    addEventListener: (type, listener) => (page.listeners[type] ??= []).push(listener),
  };
  show(page.root, {}, { id: 'step', target: 'target', placement: 'bottom', timeout: 1000, dismissible: true, usable: true, advanceOnClick: false, ...step });
  page.frame();
  return page;
}

afterEach(() => hide());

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
  page.scroll = 0;
  page.frame();
  page.resize(800, 300);
  assert.equal(page.scroll, 0);
});

test('the address bar of a phone, which changes the window and not the layout, scrolls nothing', () => {
  const page = openStep();
  page.scroll = 230;
  page.frame();
  window.innerHeight = 740;
  page.frame();
  assert.equal(page.scroll, 230);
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
