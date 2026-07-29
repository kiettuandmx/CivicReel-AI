import {describe, expect, it} from 'vitest';
import {validateOutputMetadata} from './verify-output';

const validMetadata = {
  streams: [
    {
      codec_name: 'h264',
      codec_type: 'video',
      width: 1080,
      height: 1920,
      r_frame_rate: '30/1',
    },
    {
      codec_name: 'aac',
      codec_type: 'audio',
      sample_rate: '48000',
      channels: 2,
    },
  ],
  format: {
    duration: '15.000000',
    size: '1234567',
  },
};

describe('validateOutputMetadata', () => {
  it('returns the verified playback metadata for the approved MP4', () => {
    expect(validateOutputMetadata(validMetadata)).toEqual({
      videoCodec: 'h264',
      audioCodec: 'aac',
      width: 1080,
      height: 1920,
      fps: 30,
      durationSeconds: 15,
      sizeBytes: 1234567,
      hasVideo: true,
      hasAudio: true,
    });
  });

  it.each([
    {
      name: 'missing audio stream',
      metadata: {...validMetadata, streams: [validMetadata.streams[0]]},
      message: /audio stream/,
    },
    {
      name: 'wrong dimensions',
      metadata: {
        ...validMetadata,
        streams: [{...validMetadata.streams[0], width: 1920}, validMetadata.streams[1]],
      },
      message: /1080x1920/,
    },
    {
      name: 'wrong frame rate',
      metadata: {
        ...validMetadata,
        streams: [
          {...validMetadata.streams[0], r_frame_rate: '25/1'},
          validMetadata.streams[1],
        ],
      },
      message: /30 FPS/,
    },
    {
      name: 'duration outside tolerance',
      metadata: {
        ...validMetadata,
        format: {...validMetadata.format, duration: '15.200000'},
      },
      message: /14.9-15.1 seconds/,
    },
    {
      name: 'missing duration',
      metadata: {
        ...validMetadata,
        format: {size: validMetadata.format.size},
      },
      message: /finite duration/,
    },
  ])('rejects $name', ({metadata, message}) => {
    expect(() => validateOutputMetadata(metadata)).toThrow(message);
  });
});
