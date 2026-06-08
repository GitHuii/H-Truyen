<template>
  <footer class="footer">
    <div class="footer-container">
      <div class="footer-brand">
        <div class="logo">
          <span class="material-icons-round logo-icon">auto_stories</span> H-Truyen
        </div>
        <p class="footer-desc">
          Hệ thống đọc truyện tranh Webtoon cao cấp. Trải nghiệm đọc mượt mà, tốc độ tối ưu, cập nhật nhanh nhất từ các nguồn truyện uy tín.
        </p>
      </div>

      <div class="footer-links-group">
        <div class="footer-links-col">
          <h4>Khám Phá</h4>
          <router-link to="/">Trang chủ</router-link>
          <router-link to="/search">Tìm kiếm</router-link>
          <router-link to="/list/hoan-thanh">Truyện Full</router-link>
        </div>
        <div class="footer-links-col">
          <h4>Danh Mục</h4>
          <router-link to="/list/dang-phat-hanh">Đang phát hành</router-link>
          <router-link to="/list/sap-ra-mat">Sắp ra mắt</router-link>
          <router-link to="/list/truyen-moi">Mới cập nhật</router-link>
        </div>
        <div class="footer-links-col">
          <h4>Liên Kết</h4>
          <a href="#">Điều khoản sử dụng</a>
          <a href="#">Chính sách bảo mật</a>
          <a href="#">Báo cáo vi phạm</a>
        </div>
      </div>
    </div>
    <div class="footer-bottom">
      <p>&copy; 2026 H-Truyen. All rights reserved. Designed for ultimate reader experience.</p>
    </div>
  </footer>
</template>

<script>
export default {
  name: 'Footer'
};
</script>

<style scoped>
.footer {
  background-color: var(--bg-card);
  border-top: 1px solid var(--border-color);
  padding: 3rem 0 1.5rem 0;
  margin-top: auto;
  transition: var(--transition-main);
}

.footer-container {
  max-width: 1200px;
  margin: 0 auto;
  padding: 0 1.5rem;
  display: flex;
  justify-content: space-between;
  gap: 3rem;
  flex-wrap: wrap;
}

.footer-brand {
  flex: 1 1 300px;
}

.footer-desc {
  color: var(--text-muted);
  font-size: 0.9rem;
  margin-top: 1rem;
  line-height: 1.6;
  max-width: 400px;
}

.logo-icon {
  margin-right: 0.25rem;
  font-size: 1.75rem !important;
  vertical-align: middle;
  background: linear-gradient(135deg, var(--color-primary), var(--color-secondary));
  -webkit-background-clip: text;
  -webkit-text-fill-color: transparent;
  display: inline-block;
}

.footer-links-group {
  display: flex;
  gap: 4rem;
  flex-wrap: wrap;
}

.footer-links-col {
  display: flex;
  flex-direction: column;
  gap: 0.75rem;
}

.footer-links-col h4 {
  font-size: 1rem;
  font-weight: 700;
  color: var(--text-main);
  margin-bottom: 0.5rem;
  position: relative;
}

.footer-links-col h4::after {
  content: '';
  position: absolute;
  bottom: -4px;
  left: 0;
  width: 24px;
  height: 2px;
  background-color: var(--color-primary);
  border-radius: var(--radius-full);
}

.footer-links-col a {
  color: var(--text-muted);
  font-size: 0.85rem;
  transition: var(--transition-fast);
}

.footer-links-col a:hover {
  color: var(--color-primary);
  transform: translateX(2px);
}

.footer-bottom {
  max-width: 1200px;
  margin: 2rem auto 0 auto;
  padding: 1.5rem 1.5rem 0 1.5rem;
  border-top: 1px solid var(--border-color);
  text-align: center;
  color: var(--text-muted);
  font-size: 0.8rem;
}

@media (max-width: 768px) {
  .footer {
    padding-bottom: 5.5rem; /* Extra padding so that the bottom navigation bar on mobile doesn't overlap footer content */
  }
  .footer-links-group {
    gap: 2rem;
    width: 100%;
    justify-content: space-between;
  }
}
</style>
