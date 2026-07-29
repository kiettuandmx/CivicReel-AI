import {spawnSync} from 'node:child_process';
import {statSync} from 'node:fs';
import {fileURLToPath} from 'node:url';
import path from 'node:path';

type MediaStream = {
  codec_name?: unknown;
  codec_type?: unknown;
  width?: unknown;
  height?: unknown;
  r_frame_rate?: unknown;
  sample_rate?: unknown;
  channels?: unknown;
};

type OutputMetadata = {
  streams?: unknown;
  format?: {
    duration?: unknown;
    size?: unknown;
  };
};

export type VerifiedOutputMetadata = {
  videoCodec: string;
  audioCodec: string;
  width: number;
  height: number;
  fps: number;
  durationSeconds: number;
  sizeBytes: number;
  hasVideo: true;
  hasAudio: true;
};

const parseFrameRate = (frameRate: unknown): number => {
  if (typeof frameRate !== 'string') {
    return Number.NaN;
  }
  const [numerator, denominator] = frameRate.split('/').map(Number);
  return numerator / denominator;
};

export const validateOutputMetadata = (
  input: unknown,
): VerifiedOutputMetadata => {
  const metadata = input as OutputMetadata;
  const streams = Array.isArray(metadata?.streams)
    ? (metadata.streams as MediaStream[])
    : [];
  const video = streams.find((stream) => stream.codec_type === 'video');
  const audio = streams.find((stream) => stream.codec_type === 'audio');

  if (!video) {
    throw new Error('Expected a video stream');
  }
  if (!audio) {
    throw new Error('Expected an audio stream');
  }
  if (video.width !== 1080 || video.height !== 1920) {
    throw new Error('Expected video dimensions 1080x1920');
  }

  const fps = parseFrameRate(video.r_frame_rate);
  if (fps !== 30) {
    throw new Error(`Expected 30 FPS; received ${String(video.r_frame_rate)}`);
  }

  const durationSeconds = Number(metadata?.format?.duration);
  if (!Number.isFinite(durationSeconds)) {
    throw new Error('Expected a finite duration');
  }
  if (durationSeconds < 14.9 || durationSeconds > 15.1) {
    throw new Error(
      `Expected duration within 14.9-15.1 seconds; received ${durationSeconds}`,
    );
  }

  if (video.codec_name !== 'h264') {
    throw new Error(`Expected H.264 video; received ${String(video.codec_name)}`);
  }
  if (audio.codec_name !== 'aac') {
    throw new Error(`Expected AAC audio; received ${String(audio.codec_name)}`);
  }

  const sizeBytes = Number(metadata?.format?.size);
  if (!Number.isFinite(sizeBytes) || sizeBytes <= 0) {
    throw new Error(`Expected a nonempty MP4; received size ${sizeBytes}`);
  }

  return {
    videoCodec: video.codec_name,
    audioCodec: audio.codec_name,
    width: video.width,
    height: video.height,
    fps,
    durationSeconds,
    sizeBytes,
    hasVideo: true,
    hasAudio: true,
  };
};

const projectRoot = fileURLToPath(new URL('..', import.meta.url));
const outputPath = path.join(projectRoot, 'out', 'civicreel-poc.mp4');

const run = (): void => {
  const file = statSync(outputPath);
  if (!file.isFile() || file.size === 0) {
    throw new Error(`Expected nonempty MP4 at ${outputPath}`);
  }

  const result = spawnSync(
    'npx',
    [
      'remotion',
      'ffprobe',
      '-v',
      'error',
      '-show_entries',
      [
        'stream=codec_name,codec_type,width,height,r_frame_rate,',
        'sample_rate,channels:format=duration,size',
      ].join(''),
      '-of',
      'json',
      outputPath,
    ],
    {cwd: projectRoot, encoding: 'utf8'},
  );

  if (result.status !== 0) {
    throw new Error(result.stderr || 'Remotion ffprobe failed');
  }

  const verified = validateOutputMetadata(JSON.parse(result.stdout));
  process.stdout.write(`${JSON.stringify({path: outputPath, ...verified}, null, 2)}\n`);
};

const invokedPath = process.argv[1] ? path.resolve(process.argv[1]) : '';
if (invokedPath === fileURLToPath(import.meta.url)) {
  run();
}
