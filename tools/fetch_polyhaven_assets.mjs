import fs from 'fs/promises';
import { existsSync, createWriteStream } from 'fs';
import { Readable } from 'stream';
import { pipeline } from 'stream/promises';
import path from 'path';

const MANIFEST_PATH = 'tools/assets_manifest.json';
const USER_AGENT = 'AshesOfTheCrown/1.0 (godot-indie-game)';

async function downloadFile(url, dest) {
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

        const gltfData = data['gltf']?.['1k'];
        if (gltfData) {
            const destFolder = 'assets/models/props/' + assetId;
            try { await fs.mkdir(destFolder, { recursive: true }); } catch (e) {}

            const filesToDownload = [];
            if (gltfData['gltf']?.url) filesToDownload.push({ url: gltfData['gltf'].url, path: assetId + '.gltf' });
            if (gltfData['include']) {
                for (const [filename, fileInfo] of Object.entries(gltfData['include'])) {
                    filesToDownload.push({ url: fileInfo.url, path: filename });
                }
            }

            for (const file of filesToDownload) {
                const destPath = path.join(destFolder, file.path);
                if (!existsSync(destPath)) {
                    console.log('Baixando ' + file.path + '...');
                    await downloadFile(file.url, destPath);
                }
            }
        } else {
            console.warn('Dados GLTF para ' + assetId + ' não encontrados.');
        }
    }
}

main().catch(console.error);