// Vercel findet Funktionen nur hier oben. Gearbeitet wird in netz/api
import f from '../netz/api/song.mjs';
export const config = { runtime: 'nodejs', maxDuration: 15, regions: ['fra1'] };
export default f;
