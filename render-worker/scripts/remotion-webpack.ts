import type {WebpackConfiguration} from '@remotion/cli/config';


type UnknownRecord = Record<string, unknown>;

const isRecord = (value: unknown): value is UnknownRecord =>
  typeof value === 'object' && value !== null && !Array.isArray(value);

const patchLoader = (
  loaderEntry: unknown,
  tsconfigRaw: UnknownRecord,
): unknown => {
  if (
    !isRecord(loaderEntry) ||
    typeof loaderEntry.loader !== 'string' ||
    !loaderEntry.loader.endsWith('/esbuild-loader/index.js')
  ) {
    return loaderEntry;
  }

  const currentOptions = isRecord(loaderEntry.options)
    ? loaderEntry.options
    : {};
  return {
    ...loaderEntry,
    options: {
      ...currentOptions,
      tsconfigRaw,
    },
  };
};

export const withTypeScriptTsconfigRaw = (
  current: WebpackConfiguration,
  tsconfigRaw: UnknownRecord,
): WebpackConfiguration => {
  const rules = current.module?.rules;
  if (!rules) {
    return current;
  }

  return {
    ...current,
    module: {
      ...current.module,
      rules: rules.map((rule) => {
        if (!isRecord(rule) || !Array.isArray(rule.use)) {
          return rule;
        }
        return {
          ...rule,
          use: rule.use.map((loaderEntry) =>
            patchLoader(loaderEntry, tsconfigRaw),
          ),
        };
      }),
    },
  } as WebpackConfiguration;
};
