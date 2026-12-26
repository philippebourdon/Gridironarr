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

export function downloadFolder(path, windows) {
  const value = path.trim();

  if (!absoluteFolder(value, windows)) {
    return false;
  }

  const normalized = windows ? value.replace(/\\/g, '/') : value;
  const parts = normalized.split('/').filter(Boolean);

  if (parts.includes('..') || parts.includes('.')) {
    return false;
  }

  return windows ? parts.length > (normalized.startsWith('//') ? 2 : 1) : parts.length > 0;
}

export function exactMapping(mappings, host, remotePath) {
  const windows = absoluteFolder(remotePath, true);
  const key = folderKey(remotePath, windows);
  const matches = mappings.filter((mapping) => mapping.host.toLowerCase() === host.toLowerCase() &&
    folderKey(mapping.remotePath, windows) === key);

  if (matches.length > 1) {
    throw new Error('Multiple mappings match this folder. Review them under Settings → Download Clients.');
  }

  return matches[0];
}
