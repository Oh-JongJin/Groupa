// swift-tools-version:5.9
import PackageDescription

let package = Package(
    name: "Groupa",
    platforms: [.macOS(.v13)],
    targets: [
        .executableTarget(name: "Groupa", path: "Sources/Groupa")
    ]
)
