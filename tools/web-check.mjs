// Load the published web build in headless Chrome, play briefly, and confirm progress reaches localStorage.
// Usage: node tools/web-check.mjs <url> [screenshot.png]
import { spawn } from 'node:child_process';
import { mkdtempSync, writeFileSync } from 'node:fs';
import { tmpdir } from 'node:os';
import { join } from 'node:path';

const [url, screenshot] = process.argv.slice(2);
const port = 9333;
const chrome = spawn(process.env.CHROME ?? 'google-chrome', [
    '--headless=new', `--remote-debugging-port=${port}`, '--window-size=1280,800',
    `--user-data-dir=${mkdtempSync(join(tmpdir(), 'slipwire-web-'))}`,
    '--use-angle=swiftshader', '--enable-unsafe-swiftshader', 'about:blank',
], { stdio: 'ignore' });
const sleep = ms => new Promise(r => setTimeout(r, ms));
const fail = message => { console.error(message); chrome.kill(); process.exit(1); };

let targets;
for (let i = 0; i < 50 && !targets; i++) {
    try { targets = await (await fetch(`http://127.0.0.1:${port}/json`)).json(); } catch { await sleep(200); }
}
if (!targets) fail('Chrome did not start');
const ws = new WebSocket(targets.find(t => t.type === 'page').webSocketDebuggerUrl);
await new Promise(r => ws.onopen = r);

let id = 0;
const pending = new Map();
const errors = [];
ws.onmessage = event => {
    const msg = JSON.parse(event.data);
    if (pending.has(msg.id)) { pending.get(msg.id)(msg.result); pending.delete(msg.id); }
    if (msg.method === 'Runtime.exceptionThrown') errors.push(msg.params.exceptionDetails.exception?.description);
};
const send = (method, params = {}) => new Promise(r => {
    pending.set(++id, r);
    ws.send(JSON.stringify({ id, method, params }));
});
const evaluate = async expression =>
    (await send('Runtime.evaluate', { expression, returnByValue: true, awaitPromise: true })).result.value;

await send('Runtime.enable');
await send('Page.navigate', { url });
for (let i = 0; i < 240 && !(await evaluate("document.body?.classList.contains('ready') ?? false")); i++) await sleep(250);
if (errors.length) fail(`Page errors: ${errors.join('\n')}`);
if (!(await evaluate("document.body.classList.contains('ready')"))) fail('Game did not start within 60 s');

const fps = await evaluate(`new Promise(r => { let n = 0; const s = performance.now();
    const f = () => { n++; performance.now() - s < 2000 ? requestAnimationFrame(f) : r(n / 2); }; requestAnimationFrame(f); })`);
console.log(`Browser frame rate: ${fps} FPS`);

const press = async (code, key, keyCode, ms) => {
    await send('Input.dispatchKeyEvent', { type: 'keyDown', code, key, windowsVirtualKeyCode: keyCode });
    await sleep(ms);
    await send('Input.dispatchKeyEvent', { type: 'keyUp', code, key, windowsVirtualKeyCode: keyCode });
};
// Move off the start pad, then retry. Retrying always writes a save.
await press('KeyD', 'd', 68, 600);
await press('KeyR', 'r', 82, 50);
await sleep(300);
const save = await evaluate("localStorage.getItem('slipwire-progress')");
console.log(`Saved progress: ${save}`);
if (!save || JSON.parse(save).Version !== 1) fail('Expected progress in localStorage');
if (screenshot) writeFileSync(screenshot, Buffer.from((await send('Page.captureScreenshot')).data, 'base64'));
if (errors.length) fail(`Page errors: ${errors.join('\n')}`);

ws.close();
chrome.kill();
process.exit(0);
