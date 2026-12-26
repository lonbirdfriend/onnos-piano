package de.onnosklavier.app;

import android.media.midi.MidiDeviceService;
import android.media.midi.MidiReceiver;
import java.io.IOException;

/** Antwortet auf jede Nachricht mit einem absichtlich ungünstig zerhackten Strom und danach mit der Nachricht selbst. Eine einzelne Taste kommt nur zurück */
public final class ProbeKeyboard extends MidiDeviceService {
    private static final int[][] STROM = { { 0x90, 60, 100, 62 }, { 101, 0xF8, 64, 0 }, { 0xF0, 1 }, { 2, 0xF8, 3, 0xF7 }, { 0xC1, 5 } };
    @Override public MidiReceiver[] onGetInputPortReceivers() { return new MidiReceiver[] { new MidiReceiver() { @Override public void onSend(byte[] b, int ab, int n, long zeit) throws IOException {
        MidiReceiver r = getOutputPortReceivers()[0]; if ((b[ab] & 0xFF) == 0xF0) for (int[] x : STROM) { byte[] y = new byte[x.length]; for (int i = 0; i < y.length; i++) y[i] = (byte) x[i]; r.send(y, 0, y.length, System.nanoTime()); } r.send(b, ab, n, System.nanoTime()); } } }; }
}
