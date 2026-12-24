import { readFile } from 'fs/promises';

async function fetchCharacters() {
  const manifest = JSON.parse(await readFile('./tools/characters_manifest.json', 'utf8'));
  for (const char of manifest.characters) {
    console.log(`Baixando ${char.id} de ${char.url}...`);
    // Em um cenário real, usariamos fetch aqui
  }
}

fetchCharacters().catch(console.error);