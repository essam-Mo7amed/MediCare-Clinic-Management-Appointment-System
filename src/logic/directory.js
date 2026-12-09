import { api } from './api.js';

export async function directoryResults(filters, options, request = api) {
  const query = new URLSearchParams(filters);
  const routes = [];
  if (query.get('name'))
    routes.push('/Doctors/search?name=' + encodeURIComponent(query.get('name')));
  if (query.get('city'))
    routes.push('/Doctors/by-city?city=' + encodeURIComponent(query.get('city')));
  if (query.get('specialty'))
    routes.push('/Doctors/by-specialization/' + encodeURIComponent(query.get('specialty')));
  if (!routes.length) routes.push('/Doctors');
  const [first, ...rest] = await Promise.all(routes.map((path) => request(path, options)));
  const sets = rest.map((rows) => new Set(rows.map((row) => row.doctorId)));
  return first.filter((row) => sets.every((ids) => ids.has(row.doctorId)));
}
