package com.bnem.safeeyeskids.ui.distance

import androidx.compose.foundation.layout.Column
import androidx.compose.foundation.layout.aspectRatio
import androidx.compose.foundation.layout.fillMaxWidth
import androidx.compose.material3.MaterialTheme
import androidx.compose.material3.Text
import androidx.compose.runtime.Composable
import androidx.compose.runtime.DisposableEffect
import androidx.compose.runtime.LaunchedEffect
import androidx.compose.runtime.getValue
import androidx.compose.runtime.mutableStateOf
import androidx.compose.runtime.remember
import androidx.compose.runtime.setValue
import androidx.compose.ui.Modifier
import androidx.compose.ui.draw.clip
import androidx.compose.foundation.shape.RoundedCornerShape
import androidx.compose.ui.graphics.Color
import androidx.compose.ui.platform.LocalContext
import androidx.compose.ui.text.font.FontWeight
import androidx.compose.ui.unit.dp
import androidx.compose.ui.viewinterop.AndroidView
import androidx.lifecycle.compose.LocalLifecycleOwner
import com.bnem.safeeyeskids.distance.DistanceMonitor
import com.bnem.safeeyeskids.distance.TooCloseDetector
import com.bnem.safeeyeskids.reminder.VoiceReminder
import com.pierfrancescosoffritti.androidyoutubeplayer.core.player.PlayerConstants
import com.pierfrancescosoffritti.androidyoutubeplayer.core.player.YouTubePlayer
import com.pierfrancescosoffritti.androidyoutubeplayer.core.player.listeners.AbstractYouTubePlayerListener
import com.pierfrancescosoffritti.androidyoutubeplayer.core.player.views.YouTubePlayerView

/** Video mẫu: video chính thức của Google dùng cho tài liệu IFrame Player API (cho phép nhúng). */
private const val SAMPLE_VIDEO_ID = "M7lc1UVf-VE"

/**
 * Trình phát YouTube có giám sát khoảng cách (thử nghiệm kỹ thuật, CLAUDE.md mục 13 bước 3):
 *   ngồi gần < ngưỡng liên tục 3 giây → DỪNG video + đọc câu nhắc;
 *   lùi ra ≥ ngưỡng ~1 giây          → PHÁT TIẾP (chỉ khi chính app đã dừng nó).
 *
 * Tuân thủ CLAUDE.md mục 9: chỉ dừng video bằng API của trình phát chính thức,
 * KHÔNG vẽ lớp che lên trình phát.
 */
@Composable
fun GuardedVideoPlayer(monitor: DistanceMonitor, modifier: Modifier = Modifier) {
    val context = LocalContext.current
    val lifecycleOwner = LocalLifecycleOwner.current

    var player by remember { mutableStateOf<YouTubePlayer?>(null) }
    var playerState by remember { mutableStateOf(PlayerConstants.PlayerState.UNKNOWN) }
    // Chỉ tự phát tiếp nếu chính app đã dừng video. Trẻ/phụ huynh tự bấm dừng thì không tự phát lại.
    var pausedByAlert by remember { mutableStateOf(false) }
    var isAlerting by remember { mutableStateOf(false) }
    var closeSeconds by remember { mutableStateOf(0f) }
    var ttsStatus by remember { mutableStateOf(VoiceReminder.Status.INITIALIZING) }

    val detector = remember { TooCloseDetector() }
    val voice = remember { VoiceReminder(context) { ttsStatus = it } }

    // Mỗi số đo mới → đưa vào quy tắc 3 giây → dừng / phát tiếp video.
    LaunchedEffect(monitor) {
        monitor.snapshot.collect { snapshot ->
            if (snapshot == null) return@collect
            val event = detector.onReading(snapshot.primary?.distanceCm, snapshot.timestampMs)
            closeSeconds = detector.closeStreakMs(snapshot.timestampMs) / 1000f
            when (event) {
                TooCloseDetector.Event.ALERT_STARTED -> {
                    isAlerting = true
                    if (playerState == PlayerConstants.PlayerState.PLAYING) {
                        player?.pause()
                        pausedByAlert = true
                    }
                    voice.speak(VoiceReminder.TOO_CLOSE_MESSAGE)
                }
                TooCloseDetector.Event.ALERT_CLEARED -> {
                    isAlerting = false
                    if (pausedByAlert) {
                        player?.play()
                        pausedByAlert = false
                    }
                }
                null -> Unit
            }
        }
    }

    DisposableEffect(Unit) {
        onDispose { voice.shutdown() }
    }

    Column(modifier = modifier) {
        AndroidView(
            factory = { ctx ->
                YouTubePlayerView(ctx).apply {
                    // Trình phát tự dừng khi app ra nền và tự giải phóng khi màn hình bị hủy.
                    lifecycleOwner.lifecycle.addObserver(this)
                    addYouTubePlayerListener(object : AbstractYouTubePlayerListener() {
                        override fun onReady(youTubePlayer: YouTubePlayer) {
                            player = youTubePlayer
                            youTubePlayer.cueVideo(SAMPLE_VIDEO_ID, 0f) // nạp sẵn, chờ bấm phát
                        }

                        override fun onStateChange(youTubePlayer: YouTubePlayer, state: PlayerConstants.PlayerState) {
                            playerState = state
                            // Người dùng tự bấm phát trong lúc đang cảnh báo → coi như không còn "app dừng".
                            if (state == PlayerConstants.PlayerState.PLAYING) pausedByAlert = false
                        }
                    })
                }
            },
            modifier = Modifier
                .fillMaxWidth()
                .aspectRatio(16f / 9f)
                .clip(RoundedCornerShape(12.dp)),
        )

        val (status, color) = when {
            isAlerting -> "⏸ Video đã dừng – con ngồi xa ra nhé" to Color(0xFFD32F2F)
            closeSeconds > 0f -> "Đang ngồi gần: %.1f / 3 giây".format(closeSeconds) to Color(0xFFE69500)
            else -> "Khoảng cách ổn" to Color(0xFF2E7D32)
        }
        Text(status, color = color, fontWeight = FontWeight.Bold, style = MaterialTheme.typography.bodyLarge)

        when (ttsStatus) {
            VoiceReminder.Status.MISSING_VIETNAMESE -> Text(
                "Máy chưa có giọng đọc tiếng Việt: vào Cài đặt → Chuyển văn bản thành giọng nói để tải.",
                color = Color(0xFFD32F2F),
                style = MaterialTheme.typography.bodySmall,
            )
            VoiceReminder.Status.FAILED -> Text(
                "Không khởi động được giọng nói (TextToSpeech).",
                color = Color(0xFFD32F2F),
                style = MaterialTheme.typography.bodySmall,
            )
            else -> Unit
        }
    }
}
