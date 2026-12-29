import XCTest
@testable import Groupa

final class LoginItemTests: XCTestCase {
    private func repair(wanted: Bool, registered: Bool, by build: String?) -> LoginItem.Repair {
        LoginItem.repair(wanted: wanted, registered: registered, registeredBy: build, currentBuild: "1.5.14-200-10")
    }

    func testRegisteredIsRemembered() {
        XCTAssertEqual(repair(wanted: false, registered: true, by: nil), .remember,
                       "turned on by a version that did not keep the choice yet")
        XCTAssertEqual(repair(wanted: true, registered: true, by: "1.5.13-100-10"), .remember)
        XCTAssertEqual(repair(wanted: true, registered: true, by: "1.5.14-200-10"), .remember)
    }

    func testLostByAnUpdateIsRegisteredAgain() {
        XCTAssertEqual(repair(wanted: true, registered: false, by: "1.5.13-100-10"), .register)
        XCTAssertEqual(repair(wanted: true, registered: false, by: "1.5.14-100-10"), .register,
                       "another build of the same version")
        XCTAssertEqual(repair(wanted: true, registered: false, by: nil), .register)
    }

    func testRemovedInSystemSettingsStaysRemoved() {
        XCTAssertEqual(repair(wanted: true, registered: false, by: "1.5.14-200-10"), .forget)
    }

    func testNeverChosenIsLeftAlone() {
        XCTAssertEqual(repair(wanted: false, registered: false, by: nil), .nothing)
        XCTAssertEqual(repair(wanted: false, registered: false, by: "1.5.13-100-10"), .nothing)
    }

    func testRememberKeepsTheChoiceAndTheBuild() throws {
        let name = "GroupaTests.LoginItem.\(UUID().uuidString)"
        let defaults = try XCTUnwrap(UserDefaults(suiteName: name))
        defer { defaults.removePersistentDomain(forName: name) }

        LoginItem.remember(true, defaults: defaults)
        XCTAssertTrue(defaults.bool(forKey: "loginItem.wanted"))
        XCTAssertEqual(defaults.string(forKey: "loginItem.build"), LoginItem.currentBuild)

        LoginItem.remember(false, defaults: defaults)
        XCTAssertFalse(defaults.bool(forKey: "loginItem.wanted"))
        XCTAssertNil(defaults.string(forKey: "loginItem.build"))
    }
}
