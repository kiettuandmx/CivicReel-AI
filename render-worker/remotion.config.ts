import {Config} from '@remotion/cli/config';
import {withTypeScriptTsconfigRaw} from './scripts/remotion-webpack';
import tsconfigRaw from './tsconfig.json';

Config.setBrowserExecutable('/usr/bin/google-chrome');
Config.setOverwriteOutput(true);
Config.overrideWebpackConfig((current) =>
  withTypeScriptTsconfigRaw(current, tsconfigRaw),
);
