package com.bnem.safeeyeskids.distance

import android.content.Context
import androidx.core.content.edit

/** Lưu hằng số hiệu chuẩn tay k và tuổi trên máy để lần sau mở app không phải nhập lại. */
class CalibrationStore(context: Context) {

    private val prefs = context.getSharedPreferences("distance_calibration", Context.MODE_PRIVATE)

    fun load(): Float? = if (prefs.contains(KEY_FACE_K)) prefs.getFloat(KEY_FACE_K, 0f) else null

    fun save(k: Float) = prefs.edit { putFloat(KEY_FACE_K, k) }

    fun clear() = prefs.edit { remove(KEY_FACE_K) }

    fun loadAge(): Int = prefs.getInt(KEY_AGE, DistanceMonitor.DEFAULT_AGE_YEARS)

    fun saveAge(age: Int) = prefs.edit { putInt(KEY_AGE, age) }

    private companion object {
        const val KEY_FACE_K = "face_eyes_k"
        const val KEY_AGE = "age_years"
    }
}
