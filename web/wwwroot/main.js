import { dotnet } from './_framework/dotnet.js';

const canvas = document.getElementById('canvas');
const status = document.getElementById('status');
const KEY = 'slipwire-progress';

const { setModuleImports, getAssemblyExports, getConfig, runMain } = await dotnet
    .withModuleConfig({ canvas })
    .withResourceLoader((type, name, url) => {
        if (type === 'dotnetwasm' || name.endsWith('.ogg')) status.textContent = 'Loading…';
        return url;
    })
    .create();

setModuleImports('main.js', {
    loadProgress: () => localStorage.getItem(KEY),
    storeProgress: json => localStorage.setItem(KEY, json),
});

const exports = await getAssemblyExports(getConfig().mainAssemblyName);
await runMain();
document.body.classList.add('ready');

// Keep arrow keys and space from scrolling the page.
addEventListener('keydown', e => {
    if (['ArrowUp', 'ArrowDown', 'ArrowLeft', 'ArrowRight', ' '].includes(e.key)) e.preventDefault();
});
canvas.addEventListener('pointerdown', () => canvas.focus());
canvas.focus();

const frame = () => {
    exports.WebProgram.Frame();
    requestAnimationFrame(frame);
};
requestAnimationFrame(frame);
