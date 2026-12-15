import Foundation

/// Looks for a newer release on GitHub about once a day and remembers the answer.
///
/// Unlike the Windows app, macOS only announces the new version (a row in the popup that opens the
/// release page). The user downloads and opens it, and that copy replaces this one (see Installer).
/// All members are used from the main thread; the network callback hops back to it.
final class UpdateChecker {
    static let shared = UpdateChecker()

    struct Release: Equatable {
        /// Three dotted numbers, e.g. "1.5.0".
        let version: String
        /// The release page on GitHub.
        let url: URL
    }

    private enum Keys {
        static let nextCheck = "update.nextCheck"
        static let latestVersion = "update.latestVersion"
        static let releaseURL = "update.releaseURL"
    }

    private static let latestReleaseAPI = URL(string: "https://api.github.com/repos/Oh-JongJin/Groupa/releases/latest")!
    private static let repoPrefix = "https://github.com/Oh-JongJin/Groupa/"
    private static let checkInterval: TimeInterval = 24 * 60 * 60
    /// After a failed check, or while a new release has no macOS zip yet.
    private static let retryInterval: TimeInterval = 60 * 60

    private let defaults = UserDefaults.standard
    /// Callers waiting for the check that is running (true when GitHub answered).
    private var waiters: [(Bool) -> Void] = []
    private var isChecking: Bool { !waiters.isEmpty }

    /// Called on the main thread when `available` changed after a check.
    var onChange: () -> Void = {}

    private init() {}

    static var currentVersion: String {
        (Bundle.main.object(forInfoDictionaryKey: "CFBundleShortVersionString") as? String) ?? "0.0.0"
    }

    /// The cached latest release if it is newer than this build, else nil. No network access.
    var available: Release? {
        guard let version = defaults.string(forKey: Keys.latestVersion),
              let urlString = defaults.string(forKey: Keys.releaseURL),
              let url = URL(string: urlString),
              UpdateChecker.isNewer(version, than: UpdateChecker.currentVersion) else { return nil }
        return Release(version: version, url: url)
    }

    /// Starts a check if one is due (about once a day). Returns immediately.
    func checkIfDue() {
        guard !isChecking else { return }
        let now = Date().timeIntervalSince1970
        let next = defaults.double(forKey: Keys.nextCheck) // 0 when never checked
        // Not due yet. (A time far in the future means the clock was changed: check anyway.)
        if now < next && next - now <= UpdateChecker.checkInterval + 3600 { return }

        checkNow { _ in }
    }

    /// Asks GitHub now, whatever the schedule and even if the automatic check is off (the preferences'
    /// "Check now" button). `completion` runs on the main thread: true when GitHub answered, so `available`
    /// is current; false when it could not be reached. Joins a check that is already running.
    func checkNow(completion: @escaping (Bool) -> Void) {
        waiters.append(completion)
        guard waiters.count == 1 else { return }
        let before = available

        var request = URLRequest(url: UpdateChecker.latestReleaseAPI, timeoutInterval: 15)
        // The GitHub API rejects requests without a User-Agent.
        request.setValue("Groupa/" + UpdateChecker.currentVersion, forHTTPHeaderField: "User-Agent")
        request.setValue("application/vnd.github+json", forHTTPHeaderField: "Accept")

        let task = URLSession.shared.dataTask(with: request) { [weak self] data, response, _ in
            let release: Release?
            var answered = false
            if let http = response as? HTTPURLResponse, http.statusCode == 200, let data = data {
                answered = true
                release = UpdateChecker.parse(data)
            } else {
                release = nil
            }
            DispatchQueue.main.async {
                guard let self = self else { return }
                let waiters = self.waiters
                self.waiters = []
                defer { waiters.forEach { $0(answered) } }
                if let release = release {
                    self.defaults.set(release.version, forKey: Keys.latestVersion)
                    self.defaults.set(release.url.absoluteString, forKey: Keys.releaseURL)
                }
                let interval = release != nil ? UpdateChecker.checkInterval : UpdateChecker.retryInterval
                self.defaults.set(Date().timeIntervalSince1970 + interval, forKey: Keys.nextCheck)
                if self.available != before {
                    self.onChange()
                }
            }
        }
        task.resume()
    }

    /// Reads a GitHub "release" object. Nil unless it is a usable release for macOS: not a draft or
    /// pre-release, a readable tag, and the macOS zip attached (the release workflow uploads the zips a
    /// few minutes after the release itself appears).
    static func parse(_ data: Data) -> Release? {
        guard let object = try? JSONSerialization.jsonObject(with: data),
              let root = object as? [String: Any] else { return nil }
        if (root["draft"] as? Bool) == true || (root["prerelease"] as? Bool) == true { return nil }

        guard let tag = root["tag_name"] as? String, let parts = numbers(tag) else { return nil }
        guard let assets = root["assets"] as? [[String: Any]] else { return nil }
        let hasMacZip = assets.contains { asset in
            guard let name = asset["name"] as? String else { return false }
            return name.hasSuffix("_macOS.zip")
        }
        guard hasMacZip else { return nil }

        var page = URL(string: repoPrefix + "releases/latest")!
        if let html = root["html_url"] as? String, html.hasPrefix(repoPrefix), let url = URL(string: html) {
            page = url
        }
        let version = parts.map { String($0) }.joined(separator: ".")
        return Release(version: version, url: page)
    }

    /// "v1.4.2" -> [1, 4, 2] and "1.5" -> [1, 5, 0]; nil for anything else ("v1.5.0-beta", "nightly").
    static func numbers(_ text: String) -> [Int]? {
        var trimmed = text.trimmingCharacters(in: .whitespacesAndNewlines)
        if trimmed.hasPrefix("v") || trimmed.hasPrefix("V") {
            trimmed.removeFirst()
        }
        let pieces = trimmed.components(separatedBy: ".")
        guard pieces.count >= 2, pieces.count <= 4 else { return nil }

        var result: [Int] = []
        for piece in pieces {
            guard let number = Int(piece), number >= 0 else { return nil }
            result.append(number)
        }
        while result.count < 3 {
            result.append(0)
        }
        return Array(result.prefix(3))
    }

    static func isNewer(_ version: String, than current: String) -> Bool {
        guard let new = numbers(version), let old = numbers(current) else { return false }
        return old.lexicographicallyPrecedes(new)
    }
}
