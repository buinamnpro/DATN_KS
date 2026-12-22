package com.bnem.safeeyeskids.reminder

import android.content.Context
import android.speech.tts.TextToSpeech
import android.util.Log
import java.util.Locale

/**
 * Nhắc bằng giọng nói tiếng Việt qua TextToSpeech có sẵn của Android (không cần thư viện ngoài,
 * không cần mạng nếu máy đã có giọng tiếng Việt).
 *
 * [status] cho biết máy có giọng tiếng Việt không — nhiều máy phải tải thêm gói giọng nói
 * trong Cài đặt → Chuyển văn bản thành giọng nói.
 */
class VoiceReminder(context: Context, private val onStatus: (Status) -> Unit = {}) {

    enum class Status { INITIALIZING, READY, MISSING_VIETNAMESE, FAILED }

    var status: Status = Status.INITIALIZING
        private set

    private val tts: TextToSpeech = TextToSpeech(context.applicationContext) { result ->
        status = if (result == TextToSpeech.SUCCESS) setupVietnamese() else Status.FAILED
        Log.i(TAG, "TTS status = $status")
        onStatus(status)
    }

    private fun setupVietnamese(): Status {
        val result = tts.setLanguage(VIETNAMESE)
        if (result == TextToSpeech.LANG_MISSING_DATA || result == TextToSpeech.LANG_NOT_SUPPORTED) {
            return Status.MISSING_VIETNAMESE
        }
        tts.setSpeechRate(0.9f) // đọc chậm một chút cho trẻ dễ nghe
        return Status.READY
    }

    /** Đọc câu nhắc; câu mới thay câu đang đọc (QUEUE_FLUSH) để không bị đọc chồng. */
    fun speak(text: String) {
        if (status != Status.READY) return
        tts.speak(text, TextToSpeech.QUEUE_FLUSH, null, "reminder")
    }

    fun shutdown() {
        tts.stop()
        tts.shutdown()
    }

    companion object {
        private const val TAG = "VoiceReminder"
        private val VIETNAMESE: Locale = Locale.forLanguageTag("vi-VN")
        const val TOO_CLOSE_MESSAGE = "Con ngồi xa màn hình ra một chút nhé"
    }
}
