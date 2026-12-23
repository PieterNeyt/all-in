# Puts every Old/New pair of NEEDS.md in a copy of its file. Old has to be there exactly once.
my ($needs, $root, $into) = @ARGV;
sub slurp { local $/; open my $f, '<', $_[0] or die "$_[0]: $!"; my $t = <$f>; $t =~ s/\r\n/\n/g; $t }
my %files = ('Carrying.cs' => 'Assets/Scripts/Carrying.cs', 'HostActor.cs' => 'Assets/Scripts/HostActor.cs', 'Cellar.cs' => 'Assets/Editor/Models/Cellar.cs');
for my $part (split /^## /m, slurp($needs)) {
    my ($name) = $part =~ /^[^\n]*?(\w+\.cs)/ or next;
    my $text = slurp("$root/$files{$name}");
    while ($part =~ /Old:\n```csharp\n(.*?)```\nNew:\n```csharp\n(.*?)```/sg) {
        my ($old, $new) = ($1, $2);
        my $count = () = $text =~ /\Q$old\E/g;
        die "$name: found $count times:\n$old" if $count != 1;
        $text =~ s/\Q$old\E/$new/;
    }
    open my $f, '>', "$into/$files{$name}" or die $!;
    print $f $text;
}
