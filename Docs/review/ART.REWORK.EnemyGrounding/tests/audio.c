#include <CoreAudio/CoreAudio.h>
#include <stdlib.h>
#include <stdio.h>
static UInt32 readFlag(AudioObjectID object, AudioObjectPropertySelector key) {
    AudioObjectPropertyAddress addr = {key, kAudioObjectPropertyScopeGlobal, kAudioObjectPropertyElementMain};
    UInt32 value = 0, size = sizeof(value);
    if (object) AudioObjectGetPropertyData(object, &addr, 0, NULL, &size, &value);
    return value;
}
int main(int argc, char **argv) {
    pid_t pid = argc == 2 ? atoi(argv[1]) : 0;
    AudioObjectID device = readFlag(kAudioObjectSystemObject,kAudioHardwarePropertyDefaultOutputDevice);
    AudioObjectID process = 0;
    UInt32 size = sizeof(process);
    AudioObjectPropertyAddress addr = {kAudioHardwarePropertyTranslatePIDToProcessObject, kAudioObjectPropertyScopeGlobal, kAudioObjectPropertyElementMain};
    AudioObjectGetPropertyData(kAudioObjectSystemObject,&addr,sizeof(pid),&pid,&size,&process);
    printf("%u,%u,%u\n", readFlag(device,kAudioDevicePropertyDeviceIsAlive), readFlag(device,kAudioDevicePropertyDeviceIsRunningSomewhere),readFlag(process,kAudioProcessPropertyIsRunningOutput));
}
