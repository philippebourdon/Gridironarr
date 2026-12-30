import * as dark from './dark';
import * as light from './light';
import { packs } from './packs';

const defaultDark = window.matchMedia('(prefers-color-scheme: dark)').matches;
const auto = defaultDark ? dark : light;

export default {
  auto,
  light,
  dark,
  ...Object.fromEntries(packs.map(({ id, light: isLight, colors }) => [id, { ...(isLight ? light : dark), ...colors }]))
};
