import audioJson from '../../audio-manifest.json';
import planJson from '../../video-plan.sample.json';
import {
  AudioManifestSchema,
  VideoPlanSchema,
  type AudioManifest,
  type VideoPlan,
} from './schema';

export const loadVideoPlan = (): VideoPlan => VideoPlanSchema.parse(planJson);

export const loadInputsFromJson = (
  planInput: unknown,
  audioInput: unknown,
): {plan: VideoPlan; audio: AudioManifest} => {
  const plan = VideoPlanSchema.parse(planInput);
  const audio = AudioManifestSchema.parse(audioInput);
  plan.scenes.forEach((scene, index) => {
    const item = audio.scenes[index];
    const expectedFile = `audio/scene-${String(index + 1).padStart(2, '0')}.wav`;
    if (item.id !== scene.id || item.file !== expectedFile) {
      throw new Error(`Audio manifest mismatch at scene index ${index}`);
    }
  });
  return {plan, audio};
};

export const loadInputs = (): {plan: VideoPlan; audio: AudioManifest} =>
  loadInputsFromJson(planJson, audioJson);
