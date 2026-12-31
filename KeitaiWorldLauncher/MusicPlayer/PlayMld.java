import javax.sound.sampled.AudioFormat;
import javax.sound.sampled.AudioSystem;
import javax.sound.sampled.SourceDataLine;
import java.util.Arrays;
import opendoja.audio.mld.MLD;
import opendoja.audio.mld.MLDPlayer;
import opendoja.audio.mld.MLDSynth;

class PlayMld {
    public static void main(String[] args) throws Exception {
        int rate = 44100;
        int block = 2048;
        var sequence = new MLD(System.in.readAllBytes());
        var player = new MLDPlayer(sequence, MLDSynth.DEFAULT.createSamplerProvider(), rate);
        player.setLoopEnabled(false);
        player.setPlaybackEventsEnabled(false);
        var format = new AudioFormat(rate, 16, 2, true, false);
        try (SourceDataLine line = AudioSystem.getSourceDataLine(format)) {
            line.open(format);
            line.start();
            var samples = new float[block * 2];
            var pcm = new byte[block * 4];
            boolean inTail = false;
            int silentFrames = 0;
            while (!player.isFinished()) {
                Arrays.fill(samples, 0f);
                int frames = player.render(samples, 0, block);
                if (frames == -1) break;
                if (frames <= 0 || frames > block) throw new IllegalStateException("Invalid audio frame count");
                boolean silent = true;
                for (int i = 0; i < frames * 2; i++) {
                    int sample = Math.clamp(Math.round(samples[i] * 32768f), -32768, 32767);
                    pcm[i * 2] = (byte) sample;
                    pcm[i * 2 + 1] = (byte) (sample >> 8);
                    if (sample != 0) silent = false;
                }
                line.write(pcm, 0, frames * 4);
                if (frames < block && player.getPosition() >= 1.0) inTail = true;
                silentFrames = inTail && silent ? silentFrames + frames : 0;
                if (silentFrames >= rate) break;
            }
            line.drain();
        }
    }
}
