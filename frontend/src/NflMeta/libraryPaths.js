export function windowsPath(path) {
  return path.replace(/\//g, '\\');
}

export function absoluteFolder(path, windows) {
  if (!windows) {
    return path.startsWith('/');
  }

  const value = windowsPath(path);

  return (/^[a-z]:\\/i).test(value) || (/^\\\\[^\\?.][^\\]*\\[^\\]+/).test(value);
}

export function parentFolder(path) {
  return path.slice(0, Math.max(path.lastIndexOf('/'), path.lastIndexOf('\\')) + 1);
}

export function folderKey(path, windows) {
  const value = windows ? windowsPath(path).toLowerCase() : path;

  return windows ? value.replace(/\\+$/, '') : value.replace(/\/+$/, '');
}

// The download client can run on a different OS from Gridironarr.
export function trailing(path) {
  if ((/[\\/]$/).test(path)) {
    return path;
  }

  return path + (path.includes('\\') ? '\\' : '/');
}
