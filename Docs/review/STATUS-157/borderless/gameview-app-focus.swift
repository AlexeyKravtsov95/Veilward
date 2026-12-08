import AppKit

if CommandLine.arguments.count == 1 {
    if let app = NSWorkspace.shared.frontmostApplication { print(app.processIdentifier) }
} else if let pid = Int32(CommandLine.arguments[1]), let app = NSRunningApplication(processIdentifier: pid) {
    let activated = app.activate(options: [])
    RunLoop.current.run(until: Date().addingTimeInterval(0.25))
    print("activated=\(activated) foreground=\(NSWorkspace.shared.frontmostApplication?.processIdentifier == pid)")
}
