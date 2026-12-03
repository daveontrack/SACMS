// Landing route for each of the six official SCMS roles.
const ROLE_HOME = {
  SuperAdmin: '/',
  BusinessOwner: '/',
  Manager: '/',
  SalesManager: '/reports',
  Salesperson: '/pos',
  Accountant: '/accounting',
};

export function homeForRoles(roles = []) {
  for (const role of ['SuperAdmin', 'BusinessOwner', 'Manager', 'SalesManager', 'Salesperson', 'Accountant']) {
    if (roles.includes(role)) return ROLE_HOME[role] ?? '/';
  }
  return '/';
}
