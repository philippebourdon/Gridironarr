// Preserve an owner-supplied instance name while branding the upstream default.
export default function getInstanceName() {
  const name = window.Sonarr.instanceName;
  return !name || name === 'Sonarr' ? 'Gridironarr' : name;
}
