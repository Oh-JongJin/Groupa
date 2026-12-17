// Point the download buttons straight at the newest release files.
// Without this (or when GitHub cannot be reached) they open the release page.
fetch("https://api.github.com/repos/Oh-JongJin/Groupa/releases/latest")
  .then(function (response) { return response.ok ? response.json() : null; })
  .then(function (release) {
    if (!release || !Array.isArray(release.assets)) return;
    document.querySelectorAll("a[data-asset]").forEach(function (link) {
      var suffix = "_" + link.getAttribute("data-asset") + ".zip";
      var asset = release.assets.find(function (a) { return a.name.endsWith(suffix); });
      if (asset) link.href = asset.browser_download_url;
    });
    var version = document.querySelector("[data-version]");
    if (version && release.tag_name) {
      version.textContent = release.tag_name.replace(/^v/, "");
      version.parentElement.hidden = false;
    }
  })
  .catch(function () {});
