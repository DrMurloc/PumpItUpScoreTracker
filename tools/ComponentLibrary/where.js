/* Where things are. The mock isn't in this repo: it's in the epic's folder, notes/epics/component-library, beside the checkout.
   COMPONENT_LIBRARY=<that folder> says so when it's somewhere else. */
const fs = require('fs'), path = require('path'), EPIC = 'notes/epics/component-library';
const upFrom = at => { const found = path.join(at, EPIC), above = path.dirname(at); return fs.existsSync(found) ? found : above === at ? null : upFrom(above); };
const epic = () => {
  const found = process.env.COMPONENT_LIBRARY || upFrom(__dirname); if (found) return found;
  console.error(`No ${EPIC} beside this checkout or above it. Say where it is with COMPONENT_LIBRARY=<folder>.`); process.exit(1);
};
module.exports = { epic, repo: path.join(__dirname, '../..') };
