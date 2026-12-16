using SigurManager.Models.Departments;
using SigurManager.Models.Employees;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Windows;

namespace SigurManager
{
    public partial class PersonnelSelectionWindow : Window
    {
        private readonly PersonnelSelectionNode _root = new("Объект") { IsExpanded = true };

        internal HashSet<long> SelectedEmployeeIds => _root.DescendantsAndSelf()
            .Where(node => node.EmployeeId.HasValue && node.IsChecked == true)
            .Select(node => node.EmployeeId!.Value)
            .ToHashSet();

        internal PersonnelSelectionWindow(IReadOnlyCollection<Department> departments,
            IReadOnlyCollection<Employee> employees, IReadOnlySet<long>? selectedIds)
        {
            InitializeComponent();
            var nodes = departments.Where(department => department.Id.HasValue)
                .ToDictionary(department => department.Id!.Value,
                    department => new PersonnelSelectionNode(department.Name ?? $"Подразделение {department.Id}"));
            var parents = departments.Where(department => department.Id.HasValue)
                .ToDictionary(department => department.Id!.Value, department => department.ParentId);

            foreach (Department department in departments.OrderBy(department => department.Name))
            {
                if (department.Id is not long id || !nodes.TryGetValue(id, out var node))
                    continue;

                bool cycle = false;
                HashSet<long> visited = [id];
                long? parentId = department.ParentId;
                long? cursor = parentId;
                while (cursor is long current && current != 0 && parents.TryGetValue(current, out long? next))
                {
                    if (!visited.Add(current))
                    {
                        cycle = true;
                        break;
                    }
                    cursor = next;
                }
                if (!cycle && parentId is long parent && parent != 0 && nodes.TryGetValue(parent, out var parentNode))
                    parentNode.Add(node);
                else
                    _root.Add(node);
            }

            PersonnelSelectionNode? unassigned = null;
            HashSet<long> seenEmployees = [];
            foreach (Employee employee in employees.OrderBy(employee => employee.Name))
            {
                if (employee.Id is not long id || !seenEmployees.Add(id))
                    continue;
                PersonnelSelectionNode parent;
                if (employee.DepartmentId is long departmentId && nodes.TryGetValue(departmentId, out var department))
                    parent = department;
                else
                {
                    if (unassigned is null)
                    {
                        unassigned = new PersonnelSelectionNode("Без подразделения");
                        _root.Add(unassigned);
                    }
                    parent = unassigned;
                }
                parent.Add(new PersonnelSelectionNode(employee.Name ?? $"Сотрудник {id}", id)
                {
                    IsChecked = selectedIds is null || selectedIds.Contains(id)
                });
            }

            _root.RefreshFromChildren();
            PersonnelTree.ItemsSource = new[] { _root };
        }

        private void SelectAllButton_Click(object sender, RoutedEventArgs e) => _root.IsChecked = true;
        private void ClearButton_Click(object sender, RoutedEventArgs e) => _root.IsChecked = false;
        private void ApplyButton_Click(object sender, RoutedEventArgs e) => DialogResult = true;
        private void CancelButton_Click(object sender, RoutedEventArgs e) => DialogResult = false;
    }

    internal sealed class PersonnelSelectionNode : INotifyPropertyChanged
    {
        private bool? _isChecked = false;
        private PersonnelSelectionNode? _parent;
        public string Name { get; }
        public long? EmployeeId { get; }
        public List<PersonnelSelectionNode> Children { get; } = [];
        public bool IsExpanded { get; set; }
        public bool HasEmployees { get; private set; }
        public event PropertyChangedEventHandler? PropertyChanged;

        internal PersonnelSelectionNode(string name, long? employeeId = null)
        {
            Name = name;
            EmployeeId = employeeId;
        }

        public bool? IsChecked
        {
            get => _isChecked;
            set
            {
                if (value is not bool selected)
                    return;
                SetSubtree(selected);
                _parent?.RefreshAncestors();
            }
        }

        internal void Add(PersonnelSelectionNode child)
        {
            child._parent = this;
            Children.Add(child);
        }

        internal IEnumerable<PersonnelSelectionNode> DescendantsAndSelf()
        {
            yield return this;
            foreach (var child in Children)
                foreach (var descendant in child.DescendantsAndSelf())
                    yield return descendant;
        }

        internal void RefreshFromChildren()
        {
            foreach (var child in Children)
                child.RefreshFromChildren();
            HasEmployees = EmployeeId.HasValue || Children.Any(child => child.HasEmployees);
            if (Children.Count > 0)
                RefreshFromActiveChildren();
        }

        private void RefreshFromActiveChildren()
        {
            var active = Children.Where(child => child.HasEmployees).ToList();
            SetValue(active.Count == 0 ? false : active.All(child => child.IsChecked == true) ? true :
                active.All(child => child.IsChecked == false) ? false : null);
        }
        private void SetSubtree(bool value)
        {
            SetValue(value);
            foreach (var child in Children)
                child.SetSubtree(value);
        }

        private void RefreshAncestors()
        {
            if (Children.Count > 0)
                RefreshFromActiveChildren();
            _parent?.RefreshAncestors();
        }
        private void SetValue(bool? value)
        {
            if (_isChecked == value)
                return;
            _isChecked = value;
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(IsChecked)));
        }
    }
}
