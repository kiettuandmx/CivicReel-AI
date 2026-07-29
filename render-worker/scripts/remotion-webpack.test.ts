import type {WebpackConfiguration} from '@remotion/cli/config';
import {describe, expect, it} from 'vitest';
import {withTypeScriptTsconfigRaw} from './remotion-webpack';


describe('withTypeScriptTsconfigRaw', () => {
  it('injects tsconfigRaw only into the Remotion esbuild loader', () => {
    const tsconfigRaw = {compilerOptions: {jsx: 'react-jsx'}};
    const current = {
      module: {
        rules: [
          {
            test: /\.tsx?$/,
            use: [
              {
                loader: '/remotion/esbuild-loader/index.js',
                options: {loader: 'tsx'},
              },
              {loader: '/remotion/fast-refresh/loader.js'},
            ],
          },
        ],
      },
    } as WebpackConfiguration;

    const result = withTypeScriptTsconfigRaw(current, tsconfigRaw);
    const use = result.module?.rules?.[0];

    expect(use).toMatchObject({
      use: [
        {
          loader: '/remotion/esbuild-loader/index.js',
          options: {loader: 'tsx', tsconfigRaw},
        },
        {loader: '/remotion/fast-refresh/loader.js'},
      ],
    });
  });
});
