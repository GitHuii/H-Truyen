<template>
  <div class="container auth-page">
    <div class="auth-card">
      <h2 class="auth-title">Đăng Ký</h2>
      <p class="auth-subtitle">Tạo tài khoản đọc truyện miễn phí tại H-Truyen</p>

      <form @submit.prevent="handleRegister" class="auth-form">
        <!-- Error Message -->
        <div v-if="error" class="auth-error-banner btn-flex">
          <span class="material-icons-round" style="font-size: 18px;">error_outline</span>
          <span>{{ error }}</span>
        </div>

        <div class="form-group">
          <label class="form-label">Tên tài khoản</label>
          <input 
            v-model="username" 
            type="text" 
            placeholder="Nhập tên tài khoản..." 
            class="form-input" 
            required
            pattern="^[a-zA-Z0-9_]{3,15}$"
            title="Tên tài khoản từ 3-15 ký tự, chỉ chứa chữ cái, chữ số và dấu gạch dưới"
          />
        </div>

        <div class="form-group">
          <label class="form-label">Email</label>
          <input 
            v-model="email" 
            type="email" 
            placeholder="Nhập địa chỉ email..." 
            class="form-input" 
            required
          />
        </div>

        <div class="form-group">
          <label class="form-label">Mật khẩu</label>
          <input 
            v-model="password" 
            type="password" 
            placeholder="Nhập mật khẩu..." 
            class="form-input" 
            required
            minlength="6"
          />
        </div>

        <div class="form-group">
          <label class="form-label">Xác nhận mật khẩu</label>
          <input 
            v-model="confirmPassword" 
            type="password" 
            placeholder="Nhập lại mật khẩu..." 
            class="form-input" 
            required
          />
        </div>

        <button type="submit" :disabled="loading" class="btn btn-primary auth-submit-btn">
          {{ loading ? 'Đang đăng ký...' : 'Đăng Ký Tài Khoản' }}
        </button>
      </form>

      <div class="auth-footer">
        Đã có tài khoản? 
        <router-link to="/login" class="text-primary font-bold">Đăng nhập</router-link>
      </div>
    </div>
  </div>
</template>

<script>
import { ref } from 'vue';
import { useRouter } from 'vue-router';
import { useAuthStore } from '../stores/auth';
import { useNotificationsStore } from '../stores/notifications';

export default {
  name: 'RegisterView',
  setup() {
    const authStore = useAuthStore();
    const notificationStore = useNotificationsStore();
    const router = useRouter();

    const username = ref('');
    const email = ref('');
    const password = ref('');
    const confirmPassword = ref('');
    const loading = ref(false);
    const error = ref(null);

    const handleRegister = async () => {
      if (password.value !== confirmPassword.value) {
        error.value = 'Mật khẩu xác nhận không khớp.';
        return;
      }

      loading.value = true;
      error.value = null;

      try {
        await authStore.register(username.value, email.value, password.value);
        notificationStore.addToast('Thành công', 'Đăng ký tài khoản thành công! Hãy đăng nhập.', 'success');
        router.push('/login');
      } catch (err) {
        error.value = err.message || 'Đăng ký không thành công.';
      } finally {
        loading.value = false;
      }
    };

    return {
      username,
      email,
      password,
      confirmPassword,
      loading,
      error,
      handleRegister
    };
  }
};
</script>

<style scoped>
/* Scoped styles overrides if any, inherits main styles from auth-page */
</style>
