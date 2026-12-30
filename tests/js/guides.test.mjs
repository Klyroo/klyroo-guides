// The geometry and the storage of the browser module: node --test tests/js/*.test.mjs
import { test, beforeEach } from 'node:test';
import assert from 'node:assert/strict';
import { place, maskPath, load, save, remove } from '../../src/Klyroo.Guides/wwwroot/klyroo-guides.js';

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
