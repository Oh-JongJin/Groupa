import XCTest
@testable import Groupa

final class InstallerPlanTests: XCTestCase {
    private let applications = URL(fileURLWithPath: "/Applications")
    private let userApplications = URL(fileURLWithPath: "/Users/me/Applications")
    private let downloads = URL(fileURLWithPath: "/Users/me/Downloads/Groupa.app")
    private var installedURL: URL { applications.appendingPathComponent("Groupa.app") }

    private func copy(_ url: URL, _ version: String) -> Installer.Copy {
        Installer.Copy(url: url, version: version)
    }

    private func plan(own: Installer.Copy, running: [Installer.Copy] = [], installed: [Installer.Copy] = [],
                      readOnly: [String] = [], occupied: [String] = [], mayAsk: Bool = true,
                      askToInstall: Bool = true) -> Installer.Plan {
        Installer.plan(own: own, running: running, installed: installed,
                       applicationFolders: [applications, userApplications], appName: "Groupa.app",
                       canReplace: { url in !readOnly.contains { url.path.hasPrefix($0) } },
                       exists: { url in occupied.contains(url.path) },
                       mayAsk: mayAsk, askToInstall: askToInstall)
    }

    // MARK: Another copy is running

    func testNewerDownloadReplacesTheOlderRunningCopy() {
        let old = copy(installedURL, "1.5.7")
        XCTAssertEqual(plan(own: copy(downloads, "1.5.8"), running: [old], installed: [old]),
                       .update(target: old, running: true))
    }

    func testReplacesTheRunningCopyWhereverItIs() {
        let old = copy(URL(fileURLWithPath: "/Users/me/Desktop/Groupa.app"), "1.5.7")
        XCTAssertEqual(plan(own: copy(downloads, "1.5.8"), running: [old]), .update(target: old, running: true))
    }

    func testLeavesARunningCopyThatIsNotOlderAlone() {
        XCTAssertEqual(plan(own: copy(downloads, "1.5.8"), running: [copy(installedURL, "1.5.8")]), .quit)
        XCTAssertEqual(plan(own: copy(downloads, "1.5.7"), running: [copy(installedURL, "1.5.8")]), .quit)
        XCTAssertEqual(plan(own: copy(installedURL, "1.5.8"), running: [copy(installedURL, "1.5.8")]), .quit)
        XCTAssertEqual(plan(own: copy(downloads, "0.1.0"), running: [copy(installedURL, "1.5.8")]), .quit, "a development build")
    }

    func testALaunchWithArgumentsNeverTakesOver() {
        XCTAssertEqual(plan(own: copy(downloads, "1.5.8"), running: [copy(installedURL, "1.5.7")], mayAsk: false), .quit)
    }

    func testTakesOverInPlaceWhenTheRunningCopyCannotBeReplaced() {
        let translocated = copy(URL(fileURLWithPath: "/private/var/folders/x/AppTranslocation/y/d/Groupa.app"), "1.5.7")
        XCTAssertEqual(plan(own: copy(downloads, "1.5.8"), running: [translocated], readOnly: ["/private/var"]), .takeOver)
    }

    func testACopyInApplicationsStaysThere() {
        let old = copy(URL(fileURLWithPath: "/Users/me/Desktop/Groupa.app"), "1.5.7")
        XCTAssertEqual(plan(own: copy(installedURL, "1.5.8"), running: [old]), .takeOver)
        let inUserFolder = copy(userApplications.appendingPathComponent("Groupa.app"), "1.5.8")
        XCTAssertEqual(plan(own: inUserFolder, running: [old]), .takeOver)
    }

    func testSeveralRunningCopies() {
        let a = copy(installedURL, "1.5.6")
        let b = copy(URL(fileURLWithPath: "/Users/me/Desktop/Groupa.app"), "1.5.7")
        XCTAssertEqual(plan(own: copy(downloads, "1.5.8"), running: [a, b]), .takeOver)
        XCTAssertEqual(plan(own: copy(downloads, "1.5.7"), running: [a, b]), .quit, "one of them is not older")
    }

    func testSamePlaceIsNeverCopiedOntoItself() {
        XCTAssertEqual(plan(own: copy(downloads, "1.5.8"), running: [copy(downloads, "1.5.7")]), .takeOver)
    }

    // MARK: Nothing is running

    func testRunsFromApplications() {
        XCTAssertEqual(plan(own: copy(installedURL, "1.5.8"), installed: [copy(installedURL, "1.5.8")]), .run)
        XCTAssertEqual(plan(own: copy(userApplications.appendingPathComponent("Groupa.app"), "1.5.8")), .run)
        XCTAssertEqual(plan(own: copy(applications.appendingPathComponent("Tools/Groupa.app"), "1.5.8")), .run)
    }

    func testOffersToUpdateTheOlderInstalledCopy() {
        let old = copy(installedURL, "1.5.7")
        XCTAssertEqual(plan(own: copy(downloads, "1.5.8"), installed: [old]), .update(target: old, running: false))
    }

    func testRunsInPlaceWhenTheInstalledCopyIsNotOlder() {
        XCTAssertEqual(plan(own: copy(downloads, "1.5.8"), installed: [copy(installedURL, "1.5.8")]), .run)
        XCTAssertEqual(plan(own: copy(downloads, "0.1.0"), installed: [copy(installedURL, "1.5.8")]), .run)
    }

    func testRunsInPlaceWhenTheInstalledCopyCannotBeReplaced() {
        XCTAssertEqual(plan(own: copy(downloads, "1.5.8"), installed: [copy(installedURL, "1.5.7")],
                            readOnly: ["/Applications"]), .run)
    }

    func testOffersToInstallWhenNoApplicationsFolderHasIt() {
        XCTAssertEqual(plan(own: copy(downloads, "1.5.8")), .install(target: installedURL))
        XCTAssertEqual(plan(own: copy(downloads, "1.5.8"), readOnly: ["/Applications"]),
                       .install(target: userApplications.appendingPathComponent("Groupa.app")),
                       "a standard user can't write to /Applications")
        XCTAssertEqual(plan(own: copy(downloads, "1.5.8"), readOnly: ["/Applications", "/Users/me/Applications"]), .run)
    }

    func testARenamedDownloadIsInstalledUnderTheAppsOwnName() {
        // Unzipping next to an earlier download gives "Groupa 2.app"
        let renamed = URL(fileURLWithPath: "/Users/me/Downloads/Groupa 2.app")
        XCTAssertEqual(plan(own: copy(renamed, "1.5.8")), .install(target: installedURL))
        let old = copy(installedURL, "1.5.7")
        XCTAssertEqual(plan(own: copy(renamed, "1.5.8"), installed: [old]), .update(target: old, running: false))
        XCTAssertEqual(plan(own: copy(renamed, "1.5.8"), running: [old], installed: [old]), .update(target: old, running: true))
    }

    func testNeverInstallsOverSomethingElseWithThatName() {
        XCTAssertEqual(plan(own: copy(downloads, "1.5.8"), occupied: ["/Applications/Groupa.app"]),
                       .install(target: userApplications.appendingPathComponent("Groupa.app")))
        XCTAssertEqual(plan(own: copy(downloads, "1.5.8"),
                            occupied: ["/Applications/Groupa.app", "/Users/me/Applications/Groupa.app"]), .run)
    }

    func testDoesNotAskToInstallAgain() {
        XCTAssertEqual(plan(own: copy(downloads, "1.5.8"), askToInstall: false), .run)
        // Updating an older installed copy is a different question
        let old = copy(installedURL, "1.5.7")
        XCTAssertEqual(plan(own: copy(downloads, "1.5.8"), installed: [old], askToInstall: false),
                       .update(target: old, running: false))
    }

    func testALaunchWithArgumentsNeverAsks() {
        XCTAssertEqual(plan(own: copy(downloads, "1.5.8"), mayAsk: false), .run)
        XCTAssertEqual(plan(own: copy(downloads, "1.5.8"), installed: [copy(installedURL, "1.5.7")], mayAsk: false), .run)
    }

    // MARK: Helpers

    func testIsInside() {
        XCTAssertTrue(Installer.isInside(installedURL, folder: applications))
        XCTAssertTrue(Installer.isInside(installedURL, folder: URL(fileURLWithPath: "/Applications/")))
        XCTAssertFalse(Installer.isInside(URL(fileURLWithPath: "/Applications2/Groupa.app"), folder: applications))
        XCTAssertFalse(Installer.isInside(downloads, folder: applications))
        XCTAssertFalse(Installer.isInside(applications, folder: applications))
    }

    func testReplacedPID() {
        XCTAssertEqual(Installer.replacedPID(in: ["Groupa", "--replacing", "1234"]), 1234)
        XCTAssertNil(Installer.replacedPID(in: ["Groupa"]))
        XCTAssertNil(Installer.replacedPID(in: ["Groupa", "--replacing"]))
        XCTAssertNil(Installer.replacedPID(in: ["Groupa", "--replacing", "soon"]))
        XCTAssertNil(Installer.replacedPID(in: ["Groupa", "--replacing", "0"]))
        XCTAssertNil(Installer.replacedPID(in: ["Groupa", "--replacing", "-5"]))
    }

    func testTranslocatedCopiesCannotBeReplaced() {
        let url = URL(fileURLWithPath: NSTemporaryDirectory()).appendingPathComponent("AppTranslocation/x/d/Groupa.app")
        XCTAssertTrue(Installer.isTranslocated(url))
        XCTAssertFalse(Installer.canReplace(url))
        XCTAssertFalse(Installer.isTranslocated(installedURL))
    }
}

final class InstallerFileTests: XCTestCase {
    private var folder: URL!
    private let fm = FileManager.default
    private let bundleID = "io.github.oh-jongjin.groupa"

    override func setUpWithError() throws {
        folder = fm.temporaryDirectory.appendingPathComponent("GroupaInstallerTests-\(UUID().uuidString)", isDirectory: true)
        try fm.createDirectory(at: folder, withIntermediateDirectories: true)
    }

    override func tearDownWithError() throws {
        try? fm.removeItem(at: folder)
    }

    /// A folder shaped like the app bundle, with a marker file to tell copies apart.
    @discardableResult
    private func makeBundle(_ path: String, version: String, id: String? = nil) throws -> URL {
        let url = folder.appendingPathComponent(path, isDirectory: true)
        try fm.createDirectory(at: url.appendingPathComponent("Contents/MacOS"), withIntermediateDirectories: true)
        let info: NSDictionary = ["CFBundleIdentifier": id ?? bundleID, "CFBundleShortVersionString": version]
        try info.write(to: url.appendingPathComponent("Contents/Info.plist"))
        try version.write(to: url.appendingPathComponent("Contents/MacOS/Groupa"), atomically: true, encoding: .utf8)
        return url
    }

    private func marker(_ bundle: URL) -> String? {
        try? String(contentsOf: bundle.appendingPathComponent("Contents/MacOS/Groupa"), encoding: .utf8)
    }

    func testReadsACopy() throws {
        let url = try makeBundle("a/Groupa.app", version: "1.5.8")
        XCTAssertEqual(Installer.copy(at: url, bundleID: bundleID), Installer.Copy(url: url, version: "1.5.8"))
    }

    func testIgnoresOtherAppsAndMissingOnes() throws {
        let other = try makeBundle("a/Groupa.app", version: "1.5.8", id: "com.example.other")
        XCTAssertNil(Installer.copy(at: other, bundleID: bundleID))
        XCTAssertNil(Installer.copy(at: folder.appendingPathComponent("nothing/Groupa.app"), bundleID: bundleID))
    }

    func testSeesTheVersionOnDiskAfterTheBundleWasSwapped() throws {
        let url = try makeBundle("a/Groupa.app", version: "1.5.7")
        XCTAssertEqual(Installer.copy(at: url, bundleID: bundleID)?.version, "1.5.7")
        let new = try makeBundle("b/Groupa.app", version: "1.5.8")
        try Installer.replace(url, with: new)
        XCTAssertEqual(Installer.copy(at: url, bundleID: bundleID)?.version, "1.5.8")
    }

    func testReplacesAnExistingCopy() throws {
        let target = try makeBundle("Applications/Groupa.app", version: "1.5.7")
        try "left over".write(to: target.appendingPathComponent("Contents/old-file"), atomically: true, encoding: .utf8)
        let source = try makeBundle("Downloads/Groupa.app", version: "1.5.8")

        try Installer.replace(target, with: source)

        XCTAssertEqual(marker(target), "1.5.8")
        XCTAssertFalse(fm.fileExists(atPath: target.appendingPathComponent("Contents/old-file").path),
                       "the whole bundle is swapped, not merged")
        XCTAssertEqual(marker(source), "1.5.8", "the download stays where it is")
        XCTAssertEqual(try fm.contentsOfDirectory(atPath: target.deletingLastPathComponent().path), ["Groupa.app"])
    }

    func testInstallsWhereThereIsNone() throws {
        let source = try makeBundle("Downloads/Groupa.app", version: "1.5.8")
        let applications = folder.appendingPathComponent("Applications", isDirectory: true)
        try fm.createDirectory(at: applications, withIntermediateDirectories: true)
        let target = applications.appendingPathComponent("Groupa.app")

        try Installer.replace(target, with: source)

        XCTAssertEqual(marker(target), "1.5.8")
    }

    func testKeepsTheOldCopyWhenTheNewOneCannotBeCopied() throws {
        let target = try makeBundle("Applications/Groupa.app", version: "1.5.7")
        let missing = folder.appendingPathComponent("Downloads/Groupa.app")

        XCTAssertThrowsError(try Installer.replace(target, with: missing))

        XCTAssertEqual(marker(target), "1.5.7")
    }

    func testTheInstalledCopyIsNotQuarantined() throws {
        let target = try makeBundle("Applications/Groupa.app", version: "1.5.7")
        let source = try makeBundle("Downloads/Groupa.app", version: "1.5.8")
        let name = "com.apple.quarantine"
        let value = Array("0081;00000000;Test;".utf8)
        let binary = "Contents/MacOS/Groupa"
        for path in [source.path, source.appendingPathComponent(binary).path] {
            try XCTSkipIf(setxattr(path, name, value, value.count, 0, 0) != 0, "can't mark a file as downloaded here")
        }

        try Installer.replace(target, with: source)

        for path in [target.path, target.appendingPathComponent(binary).path] {
            XCTAssertEqual(getxattr(path, name, nil, 0, 0, 0), -1, path)
        }
        XCTAssertGreaterThan(getxattr(source.path, name, nil, 0, 0, 0), 0, "the download itself is not touched")
    }
}
