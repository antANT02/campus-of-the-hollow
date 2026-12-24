import fs from 'fs/promises';
import { existsSync, createWriteStream } from 'fs';
import { Readable } from 'stream';
import { pipeline } from 'stream/promises';
import path from 'path';

const MANIFEST_PATH = 'tools/assets_manifest.json';
const USER_AGENT = 'AshesOfTheCrown/1.0 (godot-indie-game)';

async function downloadFile(url, dest) {
    console.log('Baixando: ' + url + ' para ' + dest);
    const response = await fetch(url, { headers: { 'User-Agent': USER_AGENT } });
    if (!response.ok) throw new Error('Falha ao baixar ' + url + ': ' + response.statusText);
    await fs.mkdir(path.dirname(dest), { recursive: true });
    await pipeline(Readable.fromWeb(response.body), createWriteStream(dest));
}

async function main() {
    const manifestRaw = await fs.readFile(MANIFEST_PATH, 'utf-8');
    const manifest = JSON.parse(manifestRaw.replace(/^\uFEFF/, ''));

    for (const model of manifest.models) {
        const assetId = model.name;
        console.log('Processando modelo: ' + assetId + '...');

        const res = await fetch('https://api.polyhaven.com/files/' + assetId, { headers: { 'User-Agent': USER_AGENT } });
        const data = await res.json();

        // PolyHaven structure
        const gltfBase = data.gltf?.['1k'];
        
        if (gltfBase) {
            const destFolder = 'assets/models/props/' + assetId;
            try { await fs.mkdir(destFolder, { recursive: true }); } catch (e) {}

            // Baixar o GLTF principal
            if (gltfBase.gltf?.url) {
                await downloadFile(gltfBase.gltf.url, path.join(destFolder, assetId + '.gltf'));
            }

            // Baixar arquivos extras (incluindo o .bin) a partir de 'include'
            if (gltfBase.gltf?.include) {
                for (const [filename, fileInfo] of Object.entries(gltfBase.gltf.include)) {
                    if (fileInfo.url) {
                        await downloadFile(fileInfo.url, path.join(destFolder, filename));
                    }
                }
            }

            // Baixar texturas
            for (const [key, val] of Object.entries(data)) {
                const texture = val['1k']?.jpg;
                if (texture?.url) {
                    const texFolder = path.join(destFolder, 'textures');
                    try { await fs.mkdir(texFolder, { recursive: true }); } catch (e) {}
                    await downloadFile(texture.url, path.join(texFolder, path.basename(new URL(texture.url).pathname)));
                }
            }
        }
    }
}

main().catch(console.error);