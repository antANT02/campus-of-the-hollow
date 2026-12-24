import { readFile, writeFile, mkdir } from 'fs/promises';
import { dirname } from 'path';

async function fetchCharacters() {
  const manifest = JSON.parse(await readFile('./tools/characters_manifest.json', 'utf8'));
  
  for (const asset of manifest.assets) {
    await mkdir(dirname(asset.output), { recursive: true });
    
    if (asset.mode === 'download') {
      console.log(`Baixando ${asset.id} de ${asset.url}...`);
      try {
        const response = await fetch(asset.url);
        if (!response.ok) throw new Error(`Status: ${response.status}`);
        const buffer = await response.arrayBuffer();
        if (buffer.byteLength > 0) {
          await writeFile(asset.output, Buffer.from(buffer));
          console.log(`Sucesso: ${asset.output}`);
        }
      } catch (err) {
        console.error(`Erro ao baixar ${asset.id}: ${err.message}`);
      }
    } else if (asset.mode === 'generate') {
      if (!process.env.MESHY_API_KEY) {
        console.warn(`[Aviso] MESHY_API_KEY não definida. Pulando geração de ${asset.id}.`);
        continue;
      }
      console.log(`Gerando 3D para ${asset.id} com prompt: ${asset.prompt}`);
      // Implementação simplificada de polling seria adicionada aqui
    }
  }
}

fetchCharacters().catch(console.error);