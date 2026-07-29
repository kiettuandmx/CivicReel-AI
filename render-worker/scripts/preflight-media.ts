import {existsSync, statSync} from 'node:fs';
import {dirname, resolve} from 'node:path';
import {fileURLToPath, pathToFileURL} from 'node:url';
import {loadVideoPlan} from '../src/plan/load';
import type {VideoPlan} from '../src/plan/schema';

export const requiredMediaPaths = (plan: VideoPlan): string[] => [
  ...plan.scenes.flatMap((scene) =>
    'src' in scene.media ? [scene.media.src] : [],
  ),
  plan.music.src,
];

export const assertRequiredMedia = (
  plan: VideoPlan,
  publicDir: string,
): void => {
  const missing = requiredMediaPaths(plan).filter((relativePath) => {
    const fullPath = resolve(publicDir, relativePath);
    return !existsSync(fullPath) || statSync(fullPath).size === 0;
  });

  if (missing.length > 0) {
    throw new Error(`Missing or empty media:\n${missing.join('\n')}`);
  }
};

const run = (): void => {
  const scriptDir = dirname(fileURLToPath(import.meta.url));
  const projectRoot = resolve(scriptDir, '..');
  const plan = loadVideoPlan();
  assertRequiredMedia(plan, resolve(projectRoot, 'public'));
  for (const relativePath of requiredMediaPaths(plan)) {
    console.log(relativePath);
  }
};

if (
  process.argv[1] &&
  import.meta.url === pathToFileURL(resolve(process.argv[1])).href
) {
  try {
    run();
  } catch (error) {
    console.error(error instanceof Error ? error.message : String(error));
    process.exitCode = 1;
  }
}
