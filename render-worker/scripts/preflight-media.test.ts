import {mkdtempSync} from 'node:fs';
import {tmpdir} from 'node:os';
import {join} from 'node:path';
import {describe, expect, it} from 'vitest';
import {loadVideoPlan} from '../src/plan/load';
import {assertRequiredMedia} from './preflight-media';

describe('assertRequiredMedia', () => {
  it('reports every missing external media path', () => {
    const emptyPublic = mkdtempSync(join(tmpdir(), 'civicreel-media-'));
    expect(() => assertRequiredMedia(loadVideoPlan(), emptyPublic)).toThrow(
      /videos\/students-campus\.mp4[\s\S]*images\/young-students\.jpg[\s\S]*music\/raising-me-higher\.mp3/,
    );
  });
});
