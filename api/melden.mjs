// Vercel findet Funktionen nur hier oben. Gearbeitet wird in netz/api
import f from '../netz/api/melden.mjs';
export const config = { runtime: 'nodejs', maxDuration: 40, regions: ['fra1'] };
export default f;
