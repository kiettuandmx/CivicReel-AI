import {z} from 'zod';

const MediaSchema = z.discriminatedUnion('type', [
  z
    .object({
      type: z.literal('video'),
      src: z.literal('videos/students-campus.mp4'),
    })
    .strict(),
  z
    .object({
      type: z.literal('image'),
      src: z.literal('images/young-students.jpg'),
    })
    .strict(),
  z
    .object({
      type: z.literal('motion-graphic'),
      symbols: z.tuple([
        z.literal('shield'),
        z.literal('friends'),
        z.literal('support'),
      ]),
    })
    .strict(),
]);

const SceneSchema = z
  .object({
    id: z.enum(['scene-01', 'scene-02', 'scene-03']),
    fromFrame: z.number().int(),
    durationInFrames: z.number().int(),
    media: MediaSchema,
    narration: z.string().trim().min(1),
    captions: z
      .array(
        z
          .object({
            text: z.string().trim().min(1),
            keywords: z.array(z.string().trim().min(1)).min(1),
          })
          .strict(),
      )
      .min(1),
    titleLines: z.array(z.string().trim().min(1)).min(1),
    footer: z.string().trim().min(1).optional(),
  })
  .strict();

const BaseVideoPlanSchema = z
  .object({
    version: z.literal(1),
    document: z
      .object({
        documentId: z.literal('6295593d-7226-455c-9e6a-f0d24a4167f8'),
        status: z.literal('Confirmed'),
        topic: z.literal('Phòng, chống tác hại của ma túy'),
        audience: z.tuple([z.literal('Học sinh'), z.literal('Sinh viên')]),
      })
      .strict(),
    composition: z
      .object({
        id: z.literal('CivicReelComposition'),
        width: z.literal(1080),
        height: z.literal(1920),
        fps: z.literal(30),
        durationInFrames: z.literal(450),
      })
      .strict(),
    scenes: z.tuple([SceneSchema, SceneSchema, SceneSchema]),
    music: z
      .object({
        src: z.literal('music/raising-me-higher.mp3'),
        volume: z.literal(0.12),
      })
      .strict(),
  })
  .strict();

export const VideoPlanSchema = BaseVideoPlanSchema.superRefine(
  (plan, context) => {
    const expectedStarts = [0, 150, 300];
    plan.scenes.forEach((scene, index) => {
      if (scene.fromFrame !== expectedStarts[index]) {
        context.addIssue({
          code: 'custom',
          message: 'Scenes must be contiguous at frames 0, 150, 300',
        });
      }
      if (scene.durationInFrames !== 150) {
        context.addIssue({
          code: 'custom',
          message: 'Each scene must be exactly 150 frames',
        });
      }
    });
  },
);

export type VideoPlan = z.infer<typeof VideoPlanSchema>;

const AudioSceneSchema = z
  .object({
    id: z.enum(['scene-01', 'scene-02', 'scene-03']),
    file: z.enum([
      'audio/scene-01.wav',
      'audio/scene-02.wav',
      'audio/scene-03.wav',
    ]),
    durationSeconds: z.number().positive().max(5),
    durationInFrames: z.number().int().positive().max(150),
    sampleRate: z.literal(48000),
  })
  .strict();

export const AudioManifestSchema = z
  .object({
    version: z.literal(1),
    sampleRate: z.literal(48000),
    voice: z.string().trim().min(1),
    style: z.literal('tu_nhien'),
    model: z
      .object({
        package: z.literal('vieneu'),
        packageVersion: z.literal('3.2.3'),
        repository: z.literal('pnnbao-ump/VieNeu-TTS-v3-Turbo'),
        revision: z.literal(
          '75ff82a72f54d55ed389e1eeb12041d3c4bac7d4',
        ),
        backend: z.literal('onnx-cpu-int8'),
      })
      .strict(),
    totalDurationSeconds: z.number().positive().max(15),
    scenes: z.tuple([
      AudioSceneSchema,
      AudioSceneSchema,
      AudioSceneSchema,
    ]),
  })
  .strict();

export type AudioManifest = z.infer<typeof AudioManifestSchema>;
