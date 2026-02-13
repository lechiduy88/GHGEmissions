# Design System - Hệ thống Thiết kế

## Color Palette - Bảng màu

### Primary Colors
```css
/* Environmental Green Theme */
--primary-green-dark: #2c5f2d;
--primary-green-light: #97cc04;
--primary-gradient: linear-gradient(135deg, #2c5f2d 0%, #97cc04 100%);
```

### Scope Colors (Dynamic)
```css
/* Red - Highest Emission */
--scope-red-gradient: linear-gradient(135deg, #d32f2f 0%, #b71c1c 100%);
--scope-red-border: #c62828;

/* Orange - Medium Emission */
--scope-orange-gradient: linear-gradient(135deg, #f57c00 0%, #e65100 100%);
--scope-orange-border: #ef6c00;

/* Green - Lowest Emission */
--scope-green-gradient: linear-gradient(135deg, #388e3c 0%, #1b5e20 100%);
--scope-green-border: #2e7d32;
```

### Total Emissions
```css
/* Black/Carbon Theme */
--total-gradient: linear-gradient(135deg, #434343 0%, #000000 100%);
```

### Neutral Colors
```css
--white: #ffffff;
--gray-light: rgba(255, 255, 255, 0.98);
--gray-medium: rgba(0, 0, 0, 0.08);
--gray-dark: #666666;
--text-primary: #2c5f2d;
--text-secondary: rgba(0, 0, 0, 0.65);
```

## Typography - Kiểu chữ

### Font Family
```css
font-family: -apple-system, BlinkMacSystemFont, 'Segoe UI', Roboto, 'Helvetica Neue', Arial, sans-serif;
```

### Font Sizes
```css
/* Headings */
--h1: 32px;
--h2: 28px;
--h3: 24px;
--h4: 20px;

/* Dashboard Specific */
--scope-title: 18px;      /* Scope card titles */
--value-large: 42px;      /* Main emission values */
--value-medium: 24px;     /* Secondary values */
--unit-small: 13px;       /* Unit labels (tCO₂eq) */
--body: 14px;             /* Body text */
--caption: 12px;          /* Captions, footnotes */
```

### Font Weights
```css
--weight-regular: 400;
--weight-medium: 500;
--weight-semibold: 600;
--weight-bold: 700;
```

### Line Heights
```css
--line-height-tight: 1.1;
--line-height-normal: 1.5;
--line-height-relaxed: 1.75;
```

## Spacing - Khoảng cách

### Spacing Scale
```css
--space-xs: 4px;
--space-sm: 8px;
--space-md: 16px;
--space-lg: 24px;
--space-xl: 32px;
--space-2xl: 48px;
```

### Component Spacing
```css
/* Cards */
--card-padding: 24px;
--card-gap: 16px;

/* Layout */
--header-height: 64px;
--sidebar-width: 250px;
--content-padding: 24px;
```

## Border Radius - Bo góc

```css
--radius-sm: 8px;
--radius-md: 12px;
--radius-lg: 16px;
--radius-full: 9999px;
```

## Shadows - Đổ bóng

```css
/* Card Shadows */
--shadow-sm: 0 2px 8px rgba(0, 0, 0, 0.08);
--shadow-md: 0 4px 20px rgba(0, 0, 0, 0.15);
--shadow-lg: 0 8px 24px rgba(0, 0, 0, 0.2);

/* Text Shadows */
--text-shadow: 2px 2px 4px rgba(0, 0, 0, 0.3);
```

## Effects - Hiệu ứng

### Glass Morphism
```css
background: rgba(255, 255, 255, 0.98);
backdrop-filter: blur(10px);
border: 1px solid rgba(255, 255, 255, 0.3);
```

### Hover Effects
```css
/* Card Hover */
transition: all 0.3s ease;
transform: translateY(-8px);

/* Button Hover */
transition: all 0.2s ease;
opacity: 0.8;
```

## Components - Thành phần

### Cards
```css
.card {
  background: #ffffff;
  border-radius: 12px;
  box-shadow: 0 4px 20px rgba(0, 0, 0, 0.15);
  border: 1px solid rgba(0, 0, 0, 0.08);
  padding: 24px;
}

.card-scope {
  border-left: 4px solid var(--scope-color);
  background: var(--scope-gradient);
  transition: all 0.3s ease;
}

.card-scope:hover {
  transform: translateY(-8px);
}
```

### Buttons
```css
.button-primary {
  background: var(--primary-gradient);
  color: white;
  border: none;
  border-radius: 8px;
  padding: 12px 24px;
  font-weight: 600;
  transition: all 0.2s ease;
}

.button-glass {
  background: rgba(255, 255, 255, 0.25);
  border: 1px solid rgba(255, 255, 255, 0.4);
  backdrop-filter: blur(10px);
  color: white;
}
```

### Inputs
```css
.input {
  border: 1px solid rgba(0, 0, 0, 0.15);
  border-radius: 8px;
  padding: 12px 16px;
  font-size: 14px;
  transition: all 0.2s ease;
}

.input:focus {
  border-color: var(--primary-green-dark);
  box-shadow: 0 0 0 2px rgba(44, 95, 45, 0.1);
}
```

## Layout - Bố cục

### Grid System
```css
/* Dashboard Grid */
.dashboard-grid {
  display: grid;
  grid-template-columns: repeat(auto-fit, minmax(280px, 1fr));
  gap: 16px;
}

/* Responsive Breakpoints */
@media (max-width: 576px) { /* Mobile */ }
@media (min-width: 577px) and (max-width: 768px) { /* Tablet */ }
@media (min-width: 769px) and (max-width: 992px) { /* Desktop Small */ }
@media (min-width: 993px) { /* Desktop Large */ }
```

### Fixed Layout
```css
/* Header */
.header {
  position: fixed;
  top: 0;
  left: 0;
  right: 0;
  height: 64px;
  z-index: 1000;
}

/* Sidebar */
.sidebar {
  position: fixed;
  top: 64px;
  left: 0;
  width: 250px;
  height: calc(100vh - 64px);
  overflow-y: auto;
}

/* Content */
.content {
  margin-top: 64px;
  margin-left: 250px;
  padding: 24px;
}
```

## Icons - Biểu tượng

### Scope Icons
- 🔥 Fire (Scope 1 - Direct Emissions)
- ⚡ Thunder (Scope 2 - Energy)
- 🌍 Globe (Scope 3 - Value Chain)
- 📈 Rise (Total Emissions)

### UI Icons
- 📍 Environment (Location)
- 📅 Calendar (Date)
- 🔄 Reload (Refresh)
- ℹ️ Info (Information)

## Animations - Hoạt ảnh

### Transitions
```css
/* Standard */
transition: all 0.3s ease;

/* Fast */
transition: all 0.2s ease;

/* Slow */
transition: all 0.5s ease;
```

### Keyframes
```css
@keyframes fadeIn {
  from { opacity: 0; }
  to { opacity: 1; }
}

@keyframes slideUp {
  from { transform: translateY(20px); opacity: 0; }
  to { transform: translateY(0); opacity: 1; }
}

@keyframes pulse {
  0%, 100% { opacity: 1; }
  50% { opacity: 0.5; }
}
```

## Accessibility - Khả năng tiếp cận

### Focus States
```css
:focus-visible {
  outline: 2px solid var(--primary-green-dark);
  outline-offset: 2px;
}
```

### Color Contrast
- Text on white: Minimum 4.5:1 ratio
- Large text: Minimum 3:1 ratio
- Interactive elements: Minimum 3:1 ratio

### ARIA Labels
- Use semantic HTML
- Add aria-label for icon-only buttons
- Use role attributes appropriately

## Best Practices

1. **Consistency**: Sử dụng design tokens thống nhất
2. **Responsive**: Mobile-first approach
3. **Performance**: Optimize animations, use CSS transforms
4. **Accessibility**: WCAG 2.1 AA compliance
5. **Maintainability**: Use CSS variables, avoid magic numbers
6. **Scalability**: Component-based design system
