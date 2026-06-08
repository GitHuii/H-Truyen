import { defineStore } from 'pinia';
import { request } from '../services/api';

export const useAuthStore = defineStore('auth', {
  state: () => ({
    token: localStorage.getItem('token') || '',
    refreshToken: localStorage.getItem('refreshToken') || '',
    user: JSON.parse(localStorage.getItem('user') || 'null'),
    theme: localStorage.getItem('theme') || 'dark', // Default dark theme
  }),
  
  getters: {
    isAuthenticated: (state) => !!state.token,
    isAdmin: (state) => state.user?.role === 'Admin',
    isModerator: (state) => state.user?.role === 'Admin' || state.user?.role === 'Moderator',
  },
  
  actions: {
    initTheme() {
      document.documentElement.setAttribute('data-theme', this.theme);
    },
    
    toggleTheme() {
      this.theme = this.theme === 'dark' ? 'light' : 'dark';
      localStorage.setItem('theme', this.theme);
      document.documentElement.setAttribute('data-theme', this.theme);
    },
    
    async login(usernameOrEmail, password) {
      try {
        const data = await request('/auth/login', {
          method: 'POST',
          body: JSON.stringify({ usernameOrEmail, password }),
        });
        
        this.token = data.accessToken;
        this.refreshToken = data.refreshToken;
        this.user = data.user;
        
        localStorage.setItem('token', data.accessToken);
        localStorage.setItem('refreshToken', data.refreshToken);
        localStorage.setItem('user', JSON.stringify(data.user));
        
        return data.user;
      } catch (err) {
        throw new Error(err.message || 'Đăng nhập thất bại.');
      }
    },
    
    async register(username, email, password) {
      try {
        const user = await request('/auth/register', {
          method: 'POST',
          body: JSON.stringify({ username, email, password }),
        });
        return user;
      } catch (err) {
        throw new Error(err.message || 'Đăng ký thất bại.');
      }
    },
    
    async logout() {
      const token = this.refreshToken;
      
      // Clean state first so UI updates immediately
      this.token = '';
      this.refreshToken = '';
      this.user = null;
      localStorage.removeItem('token');
      localStorage.removeItem('refreshToken');
      localStorage.removeItem('user');
      
      try {
        if (token) {
          await request('/auth/logout', {
            method: 'POST',
            body: JSON.stringify({ refreshToken: token }),
          });
        }
      } catch (err) {
        console.error('Logout request failed:', err);
      }
    },

    async fetchProfile() {
      try {
        const data = await request('/user/profile');
        this.user = data;
        localStorage.setItem('user', JSON.stringify(data));
        return data;
      } catch (err) {
        throw new Error(err.message || 'Tải thông tin cá nhân thất bại.');
      }
    },

    async updateProfile(displayName, avatarUrl, bio) {
      try {
        const data = await request('/user/profile', {
          method: 'PUT',
          body: JSON.stringify({ displayName, avatarUrl, bio })
        });
        this.user = data;
        localStorage.setItem('user', JSON.stringify(data));
        return data;
      } catch (err) {
        throw new Error(err.message || 'Cập nhật thông tin thất bại.');
      }
    },

    async updatePreferences(readerOrientation, zenModeDefault, autoNext, notificationEnabled) {
      try {
        const data = await request('/user/preferences', {
          method: 'PUT',
          body: JSON.stringify({ readerOrientation, zenModeDefault, autoNext, notificationEnabled })
        });
        this.user = data;
        localStorage.setItem('user', JSON.stringify(data));
        return data;
      } catch (err) {
        throw new Error(err.message || 'Cập nhật cấu hình thất bại.');
      }
    },

    async changePassword(currentPassword, newPassword) {
      try {
        const data = await request('/user/change-password', {
          method: 'PUT',
          body: JSON.stringify({ currentPassword, newPassword })
        });
        return data.success;
      } catch (err) {
        throw new Error(err.message || 'Đổi mật khẩu thất bại.');
      }
    },

    async revokeSessions() {
      try {
        const data = await request('/user/revoke-sessions', {
          method: 'POST',
          body: JSON.stringify({ currentRefreshToken: this.refreshToken })
        });
        return data.success;
      } catch (err) {
        throw new Error(err.message || 'Hủy phiên đăng nhập thất bại.');
      }
    },

    async deleteHistory(mangaSlug = null) {
      try {
        const url = mangaSlug ? `/user/history?mangaSlug=${mangaSlug}` : '/user/history';
        const data = await request(url, {
          method: 'DELETE'
        });
        return data.success;
      } catch (err) {
        throw new Error(err.message || 'Xóa lịch sử thất bại.');
      }
    },

    async fetchCommentHistory() {
      try {
        return await request('/user/comments');
      } catch (err) {
        throw new Error(err.message || 'Lấy lịch sử bình luận thất bại.');
      }
    }
  }
});
