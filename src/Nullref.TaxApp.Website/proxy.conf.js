// The API port lives in one place: src/Nullref.TaxApp.WebsiteApi/Properties/launchSettings.json (5290).
// Override with TAXAPP_API_URL when the API runs elsewhere.
const target = process.env.TAXAPP_API_URL ?? 'http://localhost:5290';

module.exports = {
  '/api': { target, secure: false, changeOrigin: false },
  '/swagger': { target, secure: false },
};
